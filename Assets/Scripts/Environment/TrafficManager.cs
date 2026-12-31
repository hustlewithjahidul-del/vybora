using System.Collections.Generic;
using UnityEngine;

namespace Vybora.Environment
{
    /// <summary>
    /// Lightweight mobile-friendly traffic manager steering pooled AI sedans
    /// around connected road waypoint loops with forward obstacle spacing.
    /// </summary>
    public class TrafficManager : MonoBehaviour
    {
        [System.Serializable]
        public class TrafficAgent
        {
            public Transform transform;
            public int waypointIndex;
            public float cruiseSpeed;
            public float currentSpeed;
        }

        [SerializeField] private Vector3[] loopWaypoints;
        [SerializeField] private float laneOffset = 2.6f;
        [SerializeField] private float safeDistance = 9.5f;
        [SerializeField] private LayerMask obstacleMask = ~0;

        private readonly List<TrafficAgent> _agents = new List<TrafficAgent>();

        public void ConfigureLoop(Vector3[] waypoints, int vehicleCount)
        {
            loopWaypoints = waypoints;
            SpawnAgents(vehicleCount);
        }

        private void Start()
        {
            if (loopWaypoints == null || loopWaypoints.Length < 4)
            {
                loopWaypoints = new[]
                {
                    new Vector3(-70f, 0.55f, -70f),
                    new Vector3(70f, 0.55f, -70f),
                    new Vector3(70f, 0.55f, 70f),
                    new Vector3(-70f, 0.55f, 70f)
                };
            }

            if (_agents.Count == 0)
            {
                SpawnAgents(4);
            }
        }

        private void SpawnAgents(int count)
        {
            if (loopWaypoints == null || loopWaypoints.Length < 2) return;

            Color[] colors =
            {
                new Color(0.75f, 0.78f, 0.82f),
                new Color(0.18f, 0.30f, 0.48f),
                new Color(0.55f, 0.14f, 0.14f),
                new Color(0.22f, 0.25f, 0.28f),
                new Color(0.84f, 0.76f, 0.62f)
            };

            GameObject player = GameObject.FindWithTag("Player");

            for (int i = 0; i < count; i++)
            {
                int wp = (i * loopWaypoints.Length / Mathf.Max(1, count)) % loopWaypoints.Length;
                int nextWp = (wp + 1) % loopWaypoints.Length;
                Vector3 dir = (loopWaypoints[nextWp] - loopWaypoints[wp]).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, dir);
                Vector3 spawnPos = loopWaypoints[wp] + right * laneOffset;

                if (player != null && Vector3.Distance(spawnPos, player.transform.position) < 8f)
                {
                    spawnPos += dir * 12f;
                }

                GameObject car = BuildTrafficCar($"TrafficCar_{i + 1}", colors[i % colors.Length]);
                car.transform.SetParent(transform, true);
                car.transform.position = spawnPos;
                if (dir.sqrMagnitude > 0.01f) car.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

                _agents.Add(new TrafficAgent
                {
                    transform = car.transform,
                    waypointIndex = nextWp,
                    cruiseSpeed = Random.Range(7.5f, 11.5f),
                    currentSpeed = 0f
                });
            }
        }

        private void Update()
        {
            if (loopWaypoints == null || loopWaypoints.Length < 2) return;

            foreach (TrafficAgent agent in _agents)
            {
                if (agent.transform == null) continue;

                Vector3 targetWp = loopWaypoints[agent.waypointIndex];
                Vector3 prevWp = loopWaypoints[(agent.waypointIndex - 1 + loopWaypoints.Length) % loopWaypoints.Length];
                Vector3 segDir = (targetWp - prevWp).normalized;
                Vector3 segRight = Vector3.Cross(Vector3.up, segDir);
                Vector3 laneTarget = targetWp + segRight * laneOffset;

                Vector3 toTarget = laneTarget - agent.transform.position;
                toTarget.y = 0f;
                if (toTarget.magnitude < 3.5f)
                {
                    agent.waypointIndex = (agent.waypointIndex + 1) % loopWaypoints.Length;
                }

                bool blocked = Physics.Raycast(
                    agent.transform.position + Vector3.up * 0.6f,
                    agent.transform.forward,
                    safeDistance,
                    obstacleMask,
                    QueryTriggerInteraction.Ignore);

                float desiredSpeed = blocked ? 0f : agent.cruiseSpeed;
                agent.currentSpeed = Mathf.MoveTowards(agent.currentSpeed, desiredSpeed, (blocked ? 14f : 5f) * Time.deltaTime);

                if (toTarget.sqrMagnitude > 0.1f && agent.currentSpeed > 0.1f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
                    agent.transform.rotation = Quaternion.Slerp(agent.transform.rotation, targetRot, Time.deltaTime * 4f);
                }

                agent.transform.position += agent.transform.forward * (agent.currentSpeed * Time.deltaTime);
            }
        }

        private static GameObject BuildTrafficCar(string name, Color bodyColor)
        {
            var root = new GameObject(name);
            root.tag = "TrafficVehicle";
            int layer = LayerMask.NameToLayer("Traffic");
            if (layer >= 0) root.layer = layer;

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.25f, 0f);
            col.size = new Vector3(1.82f, 1.45f, 4.2f);

            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var bodyMat = new Material(sh);
            if (bodyMat.HasProperty("_BaseColor")) bodyMat.SetColor("_BaseColor", bodyColor);
            if (bodyMat.HasProperty("_Smoothness")) bodyMat.SetFloat("_Smoothness", 0.72f);

            var glassMat = new Material(sh);
            if (glassMat.HasProperty("_BaseColor")) glassMat.SetColor("_BaseColor", new Color(0.12f, 0.18f, 0.25f));
            if (glassMat.HasProperty("_Smoothness")) glassMat.SetFloat("_Smoothness", 0.9f);

            var tyreMat = new Material(sh);
            if (tyreMat.HasProperty("_BaseColor")) tyreMat.SetColor("_BaseColor", new Color(0.09f, 0.09f, 0.1f));

            AddVisual(PrimitiveType.Cube, "Chassis", root.transform, new Vector3(0f, 0.08f, 0f), new Vector3(1.8f, 0.62f, 4.15f), bodyMat);
            AddVisual(PrimitiveType.Cube, "Cabin", root.transform, new Vector3(0f, 0.64f, -0.2f), new Vector3(1.56f, 0.56f, 2.15f), glassMat);
            AddVisual(PrimitiveType.Cylinder, "WheelFL", root.transform, new Vector3(-0.88f, -0.2f, 1.28f), new Vector3(0.64f, 0.14f, 0.64f), tyreMat, Quaternion.Euler(0f, 0f, 90f));
            AddVisual(PrimitiveType.Cylinder, "WheelFR", root.transform, new Vector3(0.88f, -0.2f, 1.28f), new Vector3(0.64f, 0.14f, 0.64f), tyreMat, Quaternion.Euler(0f, 0f, 90f));
            AddVisual(PrimitiveType.Cylinder, "WheelRL", root.transform, new Vector3(-0.88f, -0.2f, -1.28f), new Vector3(0.64f, 0.14f, 0.64f), tyreMat, Quaternion.Euler(0f, 0f, 90f));
            AddVisual(PrimitiveType.Cylinder, "WheelRR", root.transform, new Vector3(0.88f, -0.2f, -1.28f), new Vector3(0.64f, 0.14f, 0.64f), tyreMat, Quaternion.Euler(0f, 0f, 90f));
            return root;
        }

        private static void AddVisual(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = scale;
            var c = go.GetComponent<Collider>();
            if (c != null) Object.Destroy(c);
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
