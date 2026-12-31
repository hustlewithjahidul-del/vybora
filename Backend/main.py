"""
VYBORA Secure Avatar Generation Backend
Proxies client photo uploads to the documented Neural4D OpenAPI v1 endpoints
so API credentials are NEVER embedded in the Android APK.

Verified Neural4D OpenAPI v1 endpoints (https://docs.neural4d.com/en/v1-overview):
  - Base URL: https://api.neural4d.com/openapi/v1
  - POST /files                 (multipart/form-data -> HTTP 201, returns {"id": "<file_id>"})
  - POST /3dmodels/generations  (application/json     -> HTTP 202, returns {"id": "<task_id>"})
  - GET  /tasks/task-info?id=.. (HTTP 200, status queued|processing|succeeded|failed)
"""

from __future__ import annotations

import hashlib
import io
import os
import re
import time
from collections import defaultdict, deque
from typing import Any, Deque, Dict, Optional
from urllib.parse import urlsplit

import httpx
from fastapi import FastAPI, File, HTTPException, Request, UploadFile
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import JSONResponse, Response
from PIL import Image

NEURAL4D_BASE_URL = os.getenv("NEURAL4D_BASE_URL", "https://api.neural4d.com/openapi/v1").rstrip("/")
NEURAL4D_API_KEY = os.getenv("NEURAL4D_API_KEY", "").strip()
NEURAL4D_MODEL = os.getenv("NEURAL4D_MODEL", "dreamtech/neural4d-3.0")
NEURAL4D_MESH_QUALITY = os.getenv("NEURAL4D_MESH_QUALITY", "standard")
NEURAL4D_TARGET_POLYCOUNT = int(os.getenv("NEURAL4D_TARGET_POLYCOUNT", "50000"))

MAX_IMAGE_BYTES = 10 * 1024 * 1024  # 10 MB
MAX_GLB_BYTES = 80 * 1024 * 1024    # 80 MB Android safety ceiling
MIN_IMAGE_DIM = 256
RATE_LIMIT_REQUESTS = int(os.getenv("RATE_LIMIT_REQUESTS", "10"))
RATE_LIMIT_WINDOW_SEC = 60

TASK_ID_PATTERN = re.compile(r"^[A-Za-z0-9_-]{8,128}$")
ALLOWED_GLB_HOSTS = tuple(
    h.strip().lower()
    for h in os.getenv("ALLOWED_GLB_HOSTS", ".neural4d.com,.amazonaws.com").split(",")
    if h.strip()
)

app = FastAPI(title="VYBORA Avatar Backend", version="1.0.0")

cors_origins = [o.strip() for o in os.getenv("CORS_ORIGINS", "*").split(",") if o.strip()]
app.add_middleware(
    CORSMiddleware,
    allow_origins=cors_origins,
    allow_credentials=False,
    allow_methods=["GET", "POST"],
    allow_headers=["Content-Type"],
)

_rate_buckets: Dict[str, Deque[float]] = defaultdict(deque)
_task_cache: Dict[str, Dict[str, Any]] = {}


def _check_rate_limit(client_ip: str) -> None:
    now = time.monotonic()
    bucket = _rate_buckets[client_ip]
    while bucket and now - bucket[0] > RATE_LIMIT_WINDOW_SEC:
        bucket.popleft()
    if len(bucket) >= RATE_LIMIT_REQUESTS:
        raise HTTPException(status_code=429, detail="Rate limit exceeded. Please wait before retrying.")
    bucket.append(now)


def _require_api_key() -> str:
    key = os.getenv("NEURAL4D_API_KEY", NEURAL4D_API_KEY).strip()
    if not key:
        raise HTTPException(
            status_code=503,
            detail="NEURAL4D_API_KEY is not configured on the backend server.",
        )
    return key


def validate_image_upload(data: bytes, filename: str) -> tuple[str, int, int]:
    if not data or len(data) < 16:
        raise HTTPException(status_code=400, detail="Uploaded image is empty or corrupted.")
    if len(data) > MAX_IMAGE_BYTES:
        raise HTTPException(status_code=413, detail="Image exceeds the 10 MB upload limit.")

    is_jpeg = data.startswith(b"\xff\xd8\xff")
    is_png = data.startswith(b"\x89PNG\r\n\x1a\n")
    if not (is_jpeg or is_png):
        raise HTTPException(status_code=415, detail="Only valid JPG, JPEG, and PNG images are supported.")

    try:
        with Image.open(io.BytesIO(data)) as img:
            img.verify()
        with Image.open(io.BytesIO(data)) as img:
            width, height = img.size
            fmt = (img.format or "").upper()
    except Exception as exc:
        raise HTTPException(status_code=400, detail=f"Invalid image payload: {exc}") from exc

    if fmt not in {"JPEG", "PNG"}:
        raise HTTPException(status_code=415, detail="Unsupported image format.")
    if width < MIN_IMAGE_DIM or height < MIN_IMAGE_DIM:
        raise HTTPException(
            status_code=400,
            detail=f"Image dimensions must be at least {MIN_IMAGE_DIM}x{MIN_IMAGE_DIM} pixels.",
        )

    mime = "image/jpeg" if fmt == "JPEG" else "image/png"
    return mime, width, height


def validate_glb_bytes(data: bytes) -> bool:
    if len(data) < 20 or len(data) > MAX_GLB_BYTES:
        return False
    if data[:4] != b"glTF":
        return False
    version = int.from_bytes(data[4:8], "little")
    declared_len = int.from_bytes(data[8:12], "little")
    chunk_type = data[16:20]
    return version == 2 and declared_len == len(data) and chunk_type == b"JSON"


def _is_safe_download_url(url: str) -> bool:
    parsed = urlsplit(url)
    if parsed.scheme != "https" or not parsed.hostname:
        return False
    host = parsed.hostname.lower()
    if ALLOWED_GLB_HOSTS and not any(host.endswith(suffix) or host == suffix.lstrip(".") for suffix in ALLOWED_GLB_HOSTS):
        return False
    return True


def _validate_task_id(task_id: str) -> str:
    if not TASK_ID_PATTERN.match(task_id):
        raise HTTPException(status_code=400, detail="Invalid task identifier format.")
    return task_id


def create_http_client(timeout: float = 60.0) -> httpx.AsyncClient:
    return httpx.AsyncClient(timeout=timeout, follow_redirects=False)


@app.get("/health")
async def health() -> Dict[str, Any]:
    key_set = bool(os.getenv("NEURAL4D_API_KEY", NEURAL4D_API_KEY).strip())
    return {
        "status": "ok",
        "service": "vybora-avatar-backend",
        "neural4d_base_url": NEURAL4D_BASE_URL,
        "api_key_configured": key_set,
        "model": NEURAL4D_MODEL,
    }


@app.post("/api/v1/avatar/generate", status_code=202)
async def generate_avatar(request: Request, image: UploadFile = File(...)) -> Dict[str, Any]:
    client_ip = request.client.host if request.client else "unknown"
    _check_rate_limit(client_ip)
    api_key = _require_api_key()

    data = await image.read(MAX_IMAGE_BYTES + 1)
    mime, width, height = validate_image_upload(data, image.filename or "avatar.jpg")
    ext = "jpg" if mime == "image/jpeg" else "png"
    safe_name = f"vybora_{hashlib.sha256(data).hexdigest()[:12]}.{ext}"

    headers = {"Authorization": f"Bearer {api_key}"}

    async with create_http_client(timeout=60.0) as client:
        # Step 1: Upload reference image to Neural4D POST /openapi/v1/files
        upload_resp = await client.post(
            f"{NEURAL4D_BASE_URL}/files",
            headers=headers,
            files={"file": (safe_name, data, mime)},
        )
        if upload_resp.status_code != 201:
            raise HTTPException(
                status_code=502,
                detail=f"Neural4D file upload failed (HTTP {upload_resp.status_code}).",
            )
        upload_json = upload_resp.json()
        file_id = upload_json.get("id")
        if not file_id:
            raise HTTPException(status_code=502, detail="Neural4D upload did not return a file id.")

        # Step 2: Submit image-to-3D generation task POST /openapi/v1/3dmodels/generations
        gen_payload = {
            "model": NEURAL4D_MODEL,
            "n": 1,
            "mesh_quality": NEURAL4D_MESH_QUALITY,
            "topology": "triangle",
            "target_polycount": NEURAL4D_TARGET_POLYCOUNT,
            "with_texture": True,
            "with_pbr": True,
            "pose": "auto",
            "input_references": [{"type": "image", "file_id": file_id}],
        }
        gen_resp = await client.post(
            f"{NEURAL4D_BASE_URL}/3dmodels/generations",
            headers={**headers, "Content-Type": "application/json"},
            json=gen_payload,
        )
        if gen_resp.status_code != 202:
            raise HTTPException(
                status_code=502,
                detail=f"Neural4D generation failed (HTTP {gen_resp.status_code}).",
            )
        gen_json = gen_resp.json()
        task_id = gen_json.get("id")
        if not task_id:
            raise HTTPException(status_code=502, detail="Neural4D generation did not return a task id.")

    _task_cache[task_id] = {
        "created_at": time.time(),
        "file_id": file_id,
        "image_size": [width, height],
        "status": gen_json.get("status", "queued"),
    }

    return {
        "task_id": task_id,
        "file_id": file_id,
        "status": gen_json.get("status", "queued"),
        "credits_used": (gen_json.get("usage") or {}).get("credits", 0),
    }


@app.get("/api/v1/avatar/status/{task_id}")
async def get_avatar_status(task_id: str) -> Dict[str, Any]:
    task_id = _validate_task_id(task_id)
    api_key = _require_api_key()
    headers = {"Authorization": f"Bearer {api_key}"}

    async with create_http_client(timeout=30.0) as client:
        resp = await client.get(
            f"{NEURAL4D_BASE_URL}/tasks/task-info",
            headers=headers,
            params={"id": task_id},
        )
        if resp.status_code != 200:
            raise HTTPException(
                status_code=502,
                detail=f"Neural4D task lookup failed (HTTP {resp.status_code}).",
            )
        task_json = resp.json()

    status = task_json.get("status", "processing")
    result: Dict[str, Any] = {
        "task_id": task_id,
        "status": status,
        "progress": 1.0 if status == "succeeded" else (0.5 if status == "processing" else 0.15),
        "model_url": "",
        "thumbnail_url": "",
        "model_uuid": "",
        "error": "",
    }

    if status == "succeeded":
        models = ((task_json.get("output") or {}).get("models")) or []
        if models and models[0].get("status") == "succeeded":
            model = models[0]
            glb_url = ((model.get("model_urls") or {}).get("glb")) or ""
            thumb_url = ((model.get("thumbnail_urls") or {}).get("front")) or ""
            result["model_uuid"] = model.get("uuid") or ""
            result["thumbnail_url"] = thumb_url
            if glb_url:
                _task_cache.setdefault(task_id, {})["glb_url"] = glb_url
                result["model_url"] = f"/api/v1/avatar/download/{task_id}"
        else:
            result["status"] = "failed"
            result["error"] = "Neural4D returned no succeeded GLB model."
    elif status == "failed":
        err = task_json.get("error")
        result["error"] = str(err) if err else "Neural4D generation failed."

    return result


@app.get("/api/v1/avatar/download/{task_id}")
async def download_avatar_glb(task_id: str) -> Response:
    task_id = _validate_task_id(task_id)
    cached = _task_cache.get(task_id) or {}
    glb_url: Optional[str] = cached.get("glb_url")

    if not glb_url:
        # Refresh task info if cache missed (e.g., after server restart)
        status_data = await get_avatar_status(task_id)
        if status_data.get("status") != "succeeded":
            raise HTTPException(status_code=409, detail="Avatar model is not ready for download.")
        glb_url = (_task_cache.get(task_id) or {}).get("glb_url")

    if not glb_url or not _is_safe_download_url(glb_url):
        raise HTTPException(status_code=502, detail="Unsafe or missing GLB download URL.")

    async with create_http_client(timeout=120.0) as client:
        resp = await client.get(glb_url)
        if resp.status_code != 200:
            raise HTTPException(status_code=502, detail=f"GLB download failed (HTTP {resp.status_code}).")
        data = resp.content

    if not validate_glb_bytes(data):
        raise HTTPException(status_code=502, detail="Downloaded asset failed GLB v2 binary validation.")

    return Response(
        content=data,
        media_type="model/gltf-binary",
        headers={"Content-Disposition": f'attachment; filename="{task_id}.glb"'},
    )


@app.exception_handler(HTTPException)
async def http_exception_handler(_: Request, exc: HTTPException) -> JSONResponse:
    return JSONResponse(status_code=exc.status_code, content={"error": exc.detail})
