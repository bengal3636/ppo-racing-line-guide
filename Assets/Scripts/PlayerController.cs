using System.Collections;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public sealed class PlayerController : MonoBehaviour
{
    [Header("Vehicle")]
    public float maxSpeed = 240f;
    public float acceleration = 50f;
    public float deceleration = 25f;
    public float rotationSpeed = 80f;
    public float rotationDeceleration = 50f;
    public float frictionCoefficientOnGrass = 0.5f;
    public float frictionCoefficientOnRoad = 0.1f;

    [Header("Track")]
    public Collider[] Colliders;

    [Header("UI")]
    public TextMeshProUGUI countdownText;
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI finalTimeText;

    private Rigidbody vehicleRigidbody;
    private int checkpoint;
    private float timer;
    private bool completedLap;
    private bool gameStarted;
    private bool gameFinished;
    private bool onGrass;

    private void Awake()
    {
        vehicleRigidbody = GetComponent<Rigidbody>();
        vehicleRigidbody.isKinematic = true;

        if (finalTimeText != null)
        {
            finalTimeText.gameObject.SetActive(false);
        }

        StartCoroutine(StartGameAfterDelay(3f));
    }

    private void Update()
    {
        if (!gameStarted || gameFinished)
        {
            return;
        }

        timer += Time.deltaTime;
        if (timerText != null)
        {
            timerText.text = $"Time: {timer:F2}";
        }
    }

    private void FixedUpdate()
    {
        if (!gameStarted || gameFinished)
        {
            return;
        }

        ReadPlayerInput();
        ApplyFriction();
        ApplyCentrifugalForce();

        if (vehicleRigidbody.velocity.magnitude > maxSpeed)
        {
            vehicleRigidbody.velocity =
                vehicleRigidbody.velocity.normalized * maxSpeed;
        }
    }

    private IEnumerator StartGameAfterDelay(float delay)
    {
        if (countdownText != null)
        {
            countdownText.gameObject.SetActive(true);
        }

        for (int count = Mathf.CeilToInt(delay); count > 0; count--)
        {
            if (countdownText != null)
            {
                countdownText.text = count.ToString();
            }

            yield return new WaitForSeconds(1f);
        }

        if (countdownText != null)
        {
            countdownText.text = "Start!";
        }

        yield return new WaitForSeconds(1f);

        if (countdownText != null)
        {
            countdownText.gameObject.SetActive(false);
        }

        vehicleRigidbody.isKinematic = false;
        gameStarted = true;
    }

    private void ReadPlayerInput()
    {
        float moveInput = Input.GetAxis("Vertical");
        float rotateInput = Input.GetAxis("Horizontal");

        // The kart model's forward axis is its local right vector.
        if (moveInput > 0f)
        {
            vehicleRigidbody.AddForce(transform.right * acceleration);
        }
        else if (moveInput < 0f)
        {
            vehicleRigidbody.AddForce(-transform.right * deceleration);
        }
        else
        {
            vehicleRigidbody.velocity = Vector3.Lerp(
                vehicleRigidbody.velocity,
                Vector3.zero,
                deceleration * Time.deltaTime);
        }

        if (vehicleRigidbody.velocity.sqrMagnitude > 0f)
        {
            Vector3 turn =
                Vector3.up * rotateInput * rotationSpeed * Time.deltaTime;
            transform.Rotate(turn, Space.World);
        }
    }

    private void ApplyCentrifugalForce()
    {
        float speed = vehicleRigidbody.velocity.magnitude;
        if (speed <= Mathf.Epsilon)
        {
            return;
        }

        float angle = Vector3.Angle(
            transform.right,
            vehicleRigidbody.velocity.normalized);
        float radius = Mathf.Max(
            1f,
            speed / Mathf.Tan(angle * Mathf.Deg2Rad));
        Vector3 direction =
            Vector3.Cross(transform.up, vehicleRigidbody.velocity).normalized;
        Vector3 force = direction *
            (vehicleRigidbody.mass * Mathf.Pow(speed, 2) / radius);

        vehicleRigidbody.AddForce(force, ForceMode.Force);
    }

    private void ApplyFriction()
    {
        float coefficient = onGrass
            ? frictionCoefficientOnGrass
            : frictionCoefficientOnRoad;
        float normalForce =
            vehicleRigidbody.mass * Physics.gravity.magnitude;
        Vector3 force = -vehicleRigidbody.velocity.normalized *
            coefficient * normalForce;

        vehicleRigidbody.AddForce(force, ForceMode.Force);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("checkpoint"))
        {
            HandleCheckpoint(other);
        }
        else if (other.CompareTag("Finish"))
        {
            FinishRace();
        }
        else if (other.CompareTag("grass"))
        {
            onGrass = true;
        }
        else if (other.CompareTag("road"))
        {
            onGrass = false;
        }
    }

    private void HandleCheckpoint(Collider checkpointCollider)
    {
        if (completedLap || Colliders == null || Colliders.Length == 0)
        {
            return;
        }

        if (checkpointCollider != Colliders[checkpoint])
        {
            return;
        }

        checkpoint++;
        if (checkpoint >= Colliders.Length)
        {
            checkpoint = 0;
            completedLap = true;
        }
    }

    private void FinishRace()
    {
        if (!completedLap || gameFinished)
        {
            return;
        }

        gameFinished = true;
        vehicleRigidbody.velocity = Vector3.zero;
        vehicleRigidbody.angularVelocity = Vector3.zero;
        vehicleRigidbody.isKinematic = true;

        if (finalTimeText != null)
        {
            finalTimeText.text = $"Record: {timer:F2}";
            finalTimeText.gameObject.SetActive(true);
        }
    }
}
