import io
import json
import os
import struct
import sys
import unittest
from unittest.mock import patch

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.dirname(__file__)))
import main as backend  # noqa: E402


def make_jpeg_bytes(w=320, h=320):
    img = Image.new("RGB", (w, h), (40, 110, 180))
    buf = io.BytesIO()
    img.save(buf, format="JPEG")
    return buf.getvalue()


def make_png_bytes(w=300, h=300):
    img = Image.new("RGBA", (w, h), (80, 180, 120, 255))
    buf = io.BytesIO()
    img.save(buf, format="PNG")
    return buf.getvalue()


def make_valid_glb():
    doc = json.dumps({"asset": {"version": "2.0"}, "meshes": [{"primitives": [{"attributes": {"POSITION": 0}}]}]}).encode("utf-8")
    while len(doc) % 4 != 0:
        doc += b" "
    total_len = 12 + 8 + len(doc)
    return struct.pack("<III", 0x46546C67, 2, total_len) + struct.pack("<II", len(doc), 0x4E4F534A) + doc


class BackendValidationTests(unittest.TestCase):
    def test_valid_jpeg_passes(self):
        mime, w, h = backend.validate_image_upload(make_jpeg_bytes(), "me.jpg")
        self.assertEqual(mime, "image/jpeg")
        self.assertEqual((w, h), (320, 320))

    def test_valid_png_passes(self):
        mime, w, h = backend.validate_image_upload(make_png_bytes(), "me.png")
        self.assertEqual(mime, "image/png")
        self.assertEqual((w, h), (300, 300))

    def test_small_image_rejected(self):
        with self.assertRaises(backend.HTTPException) as ctx:
            backend.validate_image_upload(make_jpeg_bytes(64, 64), "tiny.jpg")
        self.assertEqual(ctx.exception.status_code, 400)

    def test_non_image_rejected(self):
        with self.assertRaises(backend.HTTPException) as ctx:
            backend.validate_image_upload(b"NOT_AN_IMAGE_FILE_DATA", "fake.jpg")
        self.assertEqual(ctx.exception.status_code, 415)

    def test_glb_validator_accepts_valid_v2(self):
        self.assertTrue(backend.validate_glb_bytes(make_valid_glb()))

    def test_glb_validator_rejects_corrupt(self):
        self.assertFalse(backend.validate_glb_bytes(b"glTF\x02\x00\x00\x00\xff\xff\xff\xff"))

    def test_safe_download_url_allowlist(self):
        self.assertTrue(backend._is_safe_download_url("https://s3.neural4d.com/results/model.glb"))
        self.assertFalse(backend._is_safe_download_url("http://s3.neural4d.com/results/model.glb"))
        self.assertFalse(backend._is_safe_download_url("https://evil.attacker.invalid/x.glb"))

    def test_missing_api_key_returns_503(self):
        with patch.dict(os.environ, {"NEURAL4D_API_KEY": ""}):
            backend.NEURAL4D_API_KEY = ""
            with self.assertRaises(backend.HTTPException) as ctx:
                backend._require_api_key()
            self.assertEqual(ctx.exception.status_code, 503)


if __name__ == "__main__":
    unittest.main()
