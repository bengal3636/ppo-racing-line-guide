using System.Collections.Generic;
using TMPro;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(LineRenderer))]
public sealed class RobotAgent : Agent
{
    [Header("Track")]
    public Transform pivotTransform;
    public Collider[] Colliders;
    public int checkpoint;

    [Header("Vehicle")]
    [SerializeField] private float maxSpeed = 240f;
    [SerializeField] private float acceleration = 600f;
    [SerializeField] private float deceleration = 450f;
    [SerializeField] private float rotationSpeed = 150f;
    [SerializeField] private float frictionCoefficientOnGrass = 0.25f;
    [SerializeField] private float frictionCoefficientOnRoad = 0.5f;

    [Header("Path guide")]
    [SerializeField] private float pathPointSpacing = 0.05f;
    [SerializeField] private float pathWidth = 5f;

    [Header("UI")]
    public TextMeshProUGUI timerText;

    private readonly List<Vector3> pathPositions = new();
    private Rigidbody robotRigidbody;
    private Renderer agentRenderer;
    private LineRenderer pathRenderer;
    private Quaternion startingRotation;
    private float lastDistanceToCheckpoint;
    private float timer;
    private bool onGrass;
    private bool completedLap;
    private bool timerStopped;

    public override void Initialize()
    {
        robotRigidbody = GetComponent<Rigidbody>();
        agentRenderer = GetComponent<Renderer>();
        pathRenderer = GetComponent<LineRenderer>();
        startingRotation = transform.rotation;

        pathRenderer.startWidth = pathWidth;
        pathRenderer.endWidth = pathWidth;
        pathRenderer.positionCount = 0;
        pathRenderer.material = new Material(Shader.Find("Sprites/Default"));
        pathRenderer.startColor = Color.white;
        pathRenderer.endColor = Color.white;
    }

    public override void OnEpisodeBegin()
    {
        if (Colliders == null || Colliders.Length == 0)
        {
            Debug.LogError("RobotAgent requires at least one checkpoint collider.");
            enabled = false;
            return;
        }

        transform.SetPositionAndRotation(
            pivotTransform.position + new Vector3(0f, 5.5f, 10f),
            startingRotation);

        robotRigidbody.isKinematic = false;
        robotRigidbody.velocity = Vector3.zero;
        robotRigidbody.angularVelocity = Vector3.zero;

        checkpoint = 0;
        completedLap = false;
        onGrass = false;
        timer = 0f;
        timerStopped = false;
        lastDistanceToCheckpoint = DistanceToCurrentTarget();

        pathPositions.Clear();
        pathRenderer.positionCount = 0;
    }

    private void Update()
    {
        if (transform.position.y < -5f)
        {
            AddReward(-5f);
            EndEpisode();
            return;
        }

        if (!timerStopped)
        {
            timer += Time.deltaTime;
            if (timerText != null)
            {
                timerText.text = $"Time: {timer:F2}";
            }
        }
    }

    private void FixedUpdate()
    {
        if (robotRigidbody == null || robotRigidbody.isKinematic)
        {
            return;
        }

        ApplyFriction();
        ApplyCentrifugalForce();
        AddPositionToPath(transform.position);
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        // 13 vector observations:
        // target offset (3), forward direction (3), velocity (3), rotation (4).
        sensor.AddObservation(CurrentTargetPosition() - transform.position);
        sensor.AddObservation(transform.forward);
        sensor.AddObservation(robotRigidbody.velocity);
        sensor.AddObservation(transform.rotation);
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        if (timerStopped)
        {
            return;
        }

        MoveAgent(actions);

        float distanceToCheckpoint = DistanceToCurrentTarget();
        if (distanceToCheckpoint < lastDistanceToCheckpoint)
        {
            AddReward(0.05f * (lastDistanceToCheckpoint - distanceToCheckpoint));
        }
        else
        {
            AddReward(-0.02f * (distanceToCheckpoint - lastDistanceToCheckpoint));
        }

        lastDistanceToCheckpoint = distanceToCheckpoint;
        AddReward(-0.005f);

        if (robotRigidbody.velocity.magnitude < 0.1f)
        {
            AddReward(-0.1f);
        }

        if (onGrass)
        {
            AddReward(-0.01f);
        }

        Vector3 directionToTarget =
            (CurrentTargetPosition() - robotRigidbody.position).normalized;
        float alignment = Vector3.Dot(
            robotRigidbody.velocity.normalized,
            directionToTarget);

        AddReward(alignment * 0.005f);
        AddReward(robotRigidbody.velocity.magnitude * 0.001f);
    }

    private void MoveAgent(ActionBuffers actions)
    {
        int throttleAction = actions.DiscreteActions[0];
        int steeringAction = actions.DiscreteActions[1];

        if (throttleAction == 1)
        {
            robotRigidbody.AddForce(transform.forward * acceleration);
        }
        else if (throttleAction == 2)
        {
            robotRigidbody.AddForce(-transform.forward * deceleration);
        }

        if (steeringAction == 1)
        {
            transform.Rotate(Vector3.up, -rotationSpeed * Time.deltaTime);
        }
        else if (steeringAction == 2)
        {
            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
        }

        if (robotRigidbody.velocity.magnitude > maxSpeed)
        {
            robotRigidbody.velocity = robotRigidbody.velocity.normalized * maxSpeed;
        }
    }

    private void ApplyCentrifugalForce()
    {
        float speed = robotRigidbody.velocity.magnitude;
        if (speed <= Mathf.Epsilon)
        {
            return;
        }

        float angle = Vector3.Angle(
            transform.forward,
            robotRigidbody.velocity.normalized);
        float radius = Mathf.Max(
            1f,
            speed / Mathf.Tan(angle * Mathf.Deg2Rad));
        Vector3 direction =
            Vector3.Cross(transform.up, robotRigidbody.velocity).normalized;
        Vector3 force = direction *
            (robotRigidbody.mass * Mathf.Pow(speed, 2) / radius);

        robotRigidbody.AddForce(force, ForceMode.Force);
    }

    private void ApplyFriction()
    {
        float coefficient = onGrass
            ? frictionCoefficientOnGrass
            : frictionCoefficientOnRoad;
        float normalForce =
            robotRigidbody.mass * Physics.gravity.magnitude;
        Vector3 force = -robotRigidbody.velocity.normalized *
            coefficient * normalForce;

        robotRigidbody.AddForce(force, ForceMode.Force);
    }

    private void AddPositionToPath(Vector3 position)
    {
        position.y = 0.5f;
        if (pathPositions.Count > 0 &&
            Vector3.Distance(pathPositions[^1], position) <= pathPointSpacing)
        {
            return;
        }

        pathPositions.Add(position);
        pathRenderer.positionCount = pathPositions.Count;
        pathRenderer.SetPositions(pathPositions.ToArray());
    }

    private Vector3 CurrentTargetPosition()
    {
        return completedLap
            ? pivotTransform.position
            : Colliders[checkpoint].transform.position;
    }

    private float DistanceToCurrentTarget()
    {
        return Vector3.Distance(transform.position, CurrentTargetPosition());
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Finish"))
        {
            if (completedLap && checkpoint == 0)
            {
                AddReward(5f);
                robotRigidbody.velocity = Vector3.zero;
                robotRigidbody.angularVelocity = Vector3.zero;
                robotRigidbody.isKinematic = true;
                transform.position += new Vector3(0f, 0f, -2f);
                timerStopped = true;
            }

            return;
        }

        if (other.CompareTag("wall"))
        {
            AddReward(-0.5f);
            EndEpisode();
            return;
        }

        if (other.CompareTag("checkpoint"))
        {
            HandleCheckpoint(other);
            return;
        }

        if (other.CompareTag("grass"))
        {
            onGrass = true;
            if (agentRenderer != null)
            {
                agentRenderer.material.color = Color.red;
            }
        }
        else if (other.CompareTag("road"))
        {
            onGrass = false;
            if (agentRenderer != null)
            {
                agentRenderer.material.color = Color.white;
            }
        }
    }

    private void HandleCheckpoint(Collider checkpointCollider)
    {
        if (completedLap || checkpointCollider != Colliders[checkpoint])
        {
            AddReward(completedLap ? -1f : -1.5f);
            EndEpisode();
            return;
        }

        checkpoint++;
        AddReward(2f);

        if (checkpoint >= Colliders.Length)
        {
            checkpoint = 0;
            completedLap = true;
            AddReward(1f);
        }

        lastDistanceToCheckpoint = DistanceToCurrentTarget();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!collision.collider.CompareTag("obs"))
        {
            return;
        }

        AddReward(-1f);
        EndEpisode();
    }
}
