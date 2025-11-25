using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody)), DisallowMultipleComponent]
public class SimpleVehicle : MonoBehaviour
{
    [Header("Wheel Suspension")]
    public float rayDistance = 0.4f;
    public Transform[] wheelPositions;
    public float springForce = 10f;
    public float springDamping = 1f;

    [Header("Ground Check")]
    public float mainCarRayDistance = 2f;

    [Header("Jumping")]
    public float upwardsForce = 8f;
    public float sidewaysForce = 0.4f;

    [Header("Movement")]
    public Transform applyForcePosition;
    public float acceleration = 16f;
    public float deceleration = 16f;
    public float maxSpeed = 10f;
    public float turnAcceleration = 0.4f;
    public float maxTurnSpeed = 0.4f;
    public float fricForce = 4f;

    private Rigidbody rb;
    private float moveInput = 0f;
    private float turnInput = 0f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        moveInput = Input.GetAxisRaw("Vertical");
        turnInput = Input.GetAxisRaw("Horizontal");

        if (Input.GetKeyDown(KeyCode.Space))
            StartCoroutine(PhysicsJump());
    }

    void FixedUpdate()
    {
        if (Physics.Raycast(transform.position, -transform.up, out RaycastHit mainCarRay, mainCarRayDistance))
        {
            Debug.DrawRay(transform.position, -transform.up * mainCarRay.distance, Color.green);
            HandleMovement(mainCarRay.normal);
            HandleTurning();
            ApplyLateralFriction();
        }
        else
        {
            Debug.DrawRay(transform.position, -transform.up * mainCarRayDistance, Color.red);
        }

        ApplyWheelForces();
        ClampVelocities();
    }

    void HandleMovement(Vector3 normal)
    {
        if (moveInput != 0f)
        {
            Vector3 force = Vector3.zero;

            if (moveInput > 0)
                force = transform.forward * acceleration;
            else if (moveInput < 0)
                force = -transform.forward * deceleration;

            Vector3 projected = Vector3.ProjectOnPlane(force, normal);

            rb.AddForceAtPosition(projected, applyForcePosition.position);

            Debug.DrawRay(applyForcePosition.position, force, Color.red);
            Debug.DrawRay(applyForcePosition.position, projected, Color.black);
        }
    }

    void HandleTurning()
    {
        if (turnInput != 0f)
        {
            rb.AddTorque(transform.up * turnInput * turnAcceleration, ForceMode.Impulse);
        }
        else
        {
            rb.angularVelocity = new Vector3(rb.angularVelocity.x, 0f, rb.angularVelocity.z);
        }
    }

    void ClampVelocities()
    {
        rb.linearVelocity = Vector3.ClampMagnitude(rb.linearVelocity, maxSpeed);
        rb.angularVelocity = Vector3.ClampMagnitude(rb.angularVelocity, maxTurnSpeed);
    }

    void ApplyLateralFriction()
    {
        Vector3 localVel = transform.InverseTransformDirection(rb.linearVelocity);
        float lateral = -localVel.x * fricForce;

        Vector3 force = transform.TransformDirection(new Vector3(lateral, 0f, 0f));
        rb.AddForceAtPosition(force, applyForcePosition.position);

        Debug.DrawRay(applyForcePosition.position, force, Color.blue);
    }

    void ApplyWheelForces()
    {
        foreach (Transform t in wheelPositions)
        {
            if (Physics.Raycast(t.position, -t.up, out RaycastHit hit, rayDistance))
            {
                float compression = 1 - (hit.distance / rayDistance);
                float force = (compression * springForce) - (springDamping * rb.GetPointVelocity(hit.point).y);

                rb.AddForceAtPosition(t.up * force, hit.point);

                Debug.DrawRay(t.position, -t.up * hit.distance, Color.green);
                Debug.DrawRay(hit.point, t.up * force, Color.cyan);
            }
            else
            {
                Debug.DrawRay(t.position, -t.up * rayDistance, Color.red);
            }
        }
    }

    IEnumerator PhysicsJump()
    {
        yield return new WaitForFixedUpdate();

        rb.AddForce(Vector3.up * upwardsForce, ForceMode.Impulse);
        Debug.DrawRay(transform.position, Vector3.up * 1f, Color.magenta, 0.3f);

        Vector3 torque = Vector3.right * GetRandomSidewaysForce() + Vector3.forward * GetRandomSidewaysForce();
        rb.AddTorque(torque, ForceMode.Impulse);
        Debug.DrawRay(transform.position, torque, Color.white, 0.3f);
    }

    float GetRandomSidewaysForce() => Random.Range(-sidewaysForce, sidewaysForce);
}
