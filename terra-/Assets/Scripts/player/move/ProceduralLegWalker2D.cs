using UnityEngine;

public class ProceduralLegWalker2D : MonoBehaviour
{
    [Header("IK Targets")]
    public Transform leftFootTarget;
    public Transform rightFootTarget;

    [Header("Foot Home Points")]
    public Transform leftFootHome;
    public Transform rightFootHome;

    [Header("Facing")]
    public Transform taz;

    [Header("Raycast")]
    public LayerMask groundMask;
    public float rayUp = 0.5f;
    public float rayDown = 1.2f;
    public float footGroundOffset = 0.03f;

    [Header("Step")]
    public float stepDistance = 0.12f;
    public float stepForwardOffset = 0.22f;
    public float stepHeight = 0.08f;
    public float stepSpeed = 14f;

    [Header("Body")]
    public Rigidbody2D rb;

    private bool leftMoving;
    private bool rightMoving;

    private Vector3 leftOld;
    private Vector3 leftTargetPos;

    private Vector3 rightOld;
    private Vector3 rightTargetPos;

    private float leftT = 1f;
    private float rightT = 1f;

    private void Awake()
    {
        if (rb == null)
            rb = GetComponentInParent<Rigidbody2D>();

        if (leftFootTarget != null)
            leftTargetPos = leftFootTarget.position;

        if (rightFootTarget != null)
            rightTargetPos = rightFootTarget.position;
    }

    private void LateUpdate()
    {
        if (leftFootTarget == null || rightFootTarget == null)
            return;

        bool flipped =
            taz != null &&
            Mathf.Abs(Mathf.DeltaAngle(taz.eulerAngles.y, 180f)) < 45f;

        Transform leftHome = flipped ? rightFootHome : leftFootHome;
        Transform rightHome = flipped ? leftFootHome : rightFootHome;

        UpdateFoot(
            leftFootTarget,
            leftHome,
            ref leftMoving,
            ref leftOld,
            ref leftTargetPos,
            ref leftT
        );

        UpdateFoot(
            rightFootTarget,
            rightHome,
            ref rightMoving,
            ref rightOld,
            ref rightTargetPos,
            ref rightT
        );
    }

    private void UpdateFoot(
        Transform foot,
        Transform home,
        ref bool moving,
        ref Vector3 oldPos,
        ref Vector3 targetPos,
        ref float t)
    {
        if (home == null)
            return;

        Vector3 desired = GetDesiredFootPosition(home);
        float dist = Vector2.Distance(foot.position, desired);

        if (!moving && dist > stepDistance)
        {
            moving = true;
            t = 0f;
            oldPos = foot.position;
            targetPos = desired;
        }

        if (moving)
        {
            t += Time.deltaTime * stepSpeed;
            t = Mathf.Clamp01(t);

            Vector3 pos;

            if (t < 0.25f)
            {
                float liftT = t / 0.25f;

                pos = oldPos;
                pos.y += Mathf.Sin(liftT * Mathf.PI * 0.5f) * stepHeight;
            }
            else
            {
                float moveT = (t - 0.25f) / 0.75f;
                moveT = Mathf.SmoothStep(0f, 1f, moveT);

                Vector3 liftedOld = oldPos + Vector3.up * stepHeight;

                pos = Vector3.Lerp(liftedOld, targetPos, moveT);
                pos.y += Mathf.Sin(moveT * Mathf.PI) * stepHeight * 0.35f;
            }

            foot.position = pos;
            foot.rotation = Quaternion.identity;

            if (t >= 1f)
            {
                foot.position = targetPos;
                foot.rotation = Quaternion.identity;
                moving = false;
                t = 1f;
            }
        }
        else
        {
            foot.position = Vector3.Lerp(
                foot.position,
                targetPos,
                Time.deltaTime * 25f
            );

            foot.rotation = Quaternion.identity;
        }
    }

    private Vector3 GetDesiredFootPosition(Transform home)
    {
        Vector3 homePos = home.position;

        float inputX = Input.GetAxisRaw("Horizontal");

        if (Mathf.Abs(inputX) > 0.01f)
        {
            float dir = Mathf.Sign(inputX);
            homePos.x += dir * stepForwardOffset;
        }

        return FindGroundPoint(homePos);
    }

    private Vector3 FindGroundPoint(Vector3 origin)
    {
        Vector3 rayOrigin = origin + Vector3.up * rayUp;

        RaycastHit2D hit = Physics2D.Raycast(
            rayOrigin,
            Vector2.down,
            rayUp + rayDown,
            groundMask
        );

        Debug.DrawRay(
            rayOrigin,
            Vector2.down * (rayUp + rayDown),
            Color.cyan
        );

        if (hit.collider)
        {
            Vector3 point = hit.point;
            point.y += footGroundOffset;
            return point;
        }

        return origin;
    }
}