using UnityEngine;

public class RobotController : MonoBehaviour
{
    [Header("Difficulty")]
    public float reactionTime = 0.30f;
    public float aimError = 1.35f;
    public float powerCooldown = 1.5f;
    public float minInversionAngle = 20f;
    public float searchRange = 1.5f;
    [Range(0f, 1f)] public float anticipateChance = 0.5f;
    public int focusHealthThreshold = 50;

    private const float DeadZone = 0.15f;
    private const float WallY = 5.0f;

    private GameManagerController gm;
    private PaddleInput input;
    private PlayerPowerController powers;
    private PlayerPowerController opponent;
    private BoxCollider2D box;

    private float targetY;
    private float error;
    private float nextThink;
    private float nextPower;
    private bool wasApproaching;
    private PowerBoxController targetBox;
    private float lastSeenY;
    private bool hasSeenBall;
    private bool searching;
    private float searchDirection;
    private bool anticipating;
    private bool controlsTelekinesis;

    public void Initialize(GameManagerController manager, PlayerPowerController rival)
    {
        gm = manager;
        opponent = rival;
        input = GetComponent<PaddleInput>();
        powers = GetComponent<PlayerPowerController>();
        box = GetComponent<BoxCollider2D>();
        input.SetCPUControl();
    }

    private float GetModifiedReactionTime()
    {
        if (gm.Player1ScoreUI.score >= focusHealthThreshold)
        {
            return reactionTime / 2.0f;
        } else
        {
            return reactionTime;
        }
    }

    private float GetModifiedAimError()
    {
        if (gm.Player1ScoreUI.score >= focusHealthThreshold)
        {
            return aimError - 0.1f;
        }
        else
        {
            return aimError;
        }
    }

    private void Update()
    {
        BallController ball = gm.Ball;

        if (!gm.gameUp || !input.enabled || ball == null || Time.timeScale == 0f)
        {
            input.SetCPUInput(0f);
            return;
        }

        if (Time.time >= nextThink)
        {
            nextThink = Time.time + GetModifiedReactionTime();
            Think(ball);
        }

        float diff = targetY - transform.position.y;
        input.SetCPUInput(Mathf.Abs(diff) > DeadZone ? Mathf.Sign(diff) : 0f);
    }

    private void Think(BallController ball)
    {
        bool approaching = !ball.isOutside &&
            Mathf.Sign(ball.direction.x) == Mathf.Sign(transform.position.x);

        if (approaching && !wasApproaching)
        {
            error = Random.Range(-GetModifiedAimError(), GetModifiedAimError()) * box.size.y / 2f;
            anticipating = Random.value < anticipateChance;
        }
        wasApproaching = approaching;

        bool holdsSoul = powers.powerContainer.hasPower &&
            powers.powerContainer.power == Power.Soul && !powers.soulDeployed;
        targetBox = holdsSoul ? FindClosestBox() : null;

        controlsTelekinesis = controlsTelekinesis && ball.isOnTelekinesis;

        if (!approaching && controlsTelekinesis && !ball.isOutside)
        {
            targetY = SteerAwayFromOpponent(ball);
        }
        else if (!approaching)
        {
            targetY = targetBox != null ? targetBox.transform.position.y : 0f;
        }
        else if (!ball.CheckForPower(Power.Invisibility))
        {
            lastSeenY = PredictY(ball, ball.direction.y);
            hasSeenBall = true;
            float aimY = lastSeenY;

            if (anticipating && OpponentHasInversion())
            {
                aimY = (lastSeenY + PredictY(ball, -ball.direction.y)) / 2f;
            }

            targetY = aimY + error;
        }
        else
        {
            SearchForBall();
        }

        if (!approaching)
        {
            hasSeenBall = false;
        }
        if (!approaching || !ball.CheckForPower(Power.Invisibility))
        {
            searching = false;
        }

        TryUsePower(ball, approaching);
    }

    private bool OpponentHasInversion()
    {
        PowerContainer container = opponent.powerContainer;
        return container.hasPower && !container.lockPower && container.power == Power.Inversion;
    }

    private float SteerAwayFromOpponent(BallController ball)
    {
        float limit = WallY - box.size.y / 2f;
        float reference = ball.CheckForPower(Power.Invisibility) ? 0f : ball.transform.position.y;
        return opponent.transform.position.y > reference ? -limit : limit;
    }

    private void SearchForBall()
    {
        float limit = WallY - box.size.y / 2f;
        float center = hasSeenBall ? lastSeenY : 0f;
        float range = hasSeenBall ? searchRange : limit;

        if (!searching)
        {
            searching = true;
            searchDirection = transform.position.y <= center ? 1f : -1f;
        }
        else if (Mathf.Abs(targetY - transform.position.y) < 0.3f)
        {
            searchDirection = -searchDirection;
        }

        targetY = Mathf.Clamp(center + searchDirection * range, -limit, limit);
    }

    private bool IsSteep(Vector2 direction)
    {
        float angle = Mathf.Atan2(Mathf.Abs(direction.y), Mathf.Abs(direction.x)) * Mathf.Rad2Deg;
        return angle >= minInversionAngle;
    }

    private PowerBoxController FindClosestBox()
    {
        PowerBoxController closest = null;
        float best = float.MaxValue;

        foreach (var candidate in FindObjectsByType<PowerBoxController>(FindObjectsSortMode.None))
        {
            if (!candidate.container.hasPower || candidate.container.lockPower)
            {
                continue;
            }

            float distance = Mathf.Abs(candidate.transform.position.y - transform.position.y);
            if (distance < best)
            {
                best = distance;
                closest = candidate;
            }
        }

        return closest;
    }

    private float PredictY(BallController ball, float directionY)
    {
        Vector2 pos = ball.transform.position;
        float half = ball.GetComponent<BoxCollider2D>().size.y / 2f;
        float min = -WallY + half;
        float max = WallY - half;

        float rawY = pos.y + directionY / ball.direction.x * (transform.position.x - pos.x);
        return min + Mathf.PingPong(rawY - min, max - min);
    }

    private void TryUsePower(BallController ball, bool approaching)
    {
        PowerContainer container = powers.powerContainer;
        if (!container.hasPower || container.lockPower || powers.soulDeployed)
        {
            return;
        }
        if (ball.isOutside || Time.time < nextPower)
        {
            return;
        }

        bool aligned = Mathf.Abs(opponent.transform.position.y - transform.position.y) < 0.8f;
        bool onMySide = ball.transform.position.x * transform.position.x > 0f;

        bool use = false;
        switch (container.power)
        {
            case Power.Shock: use = aligned; break;
            case Power.Soul:
                use = targetBox != null
                    ? Mathf.Abs(targetBox.transform.position.y - transform.position.y) < 0.3f
                    : aligned && opponent.powerContainer.hasPower;
                break;
            case Power.Inversion: use = !approaching && !onMySide && IsSteep(ball.direction); break;
            case Power.Double: use = !approaching; break;
            case Power.Invisibility: use = !approaching && !ball.CheckForPower(Power.Invisibility); break;
            case Power.Telekinesis: use = approaching && !ball.isOnTelekinesis; break;
            case Power.Portal:
                use = approaching && onMySide &&
                                           Mathf.Abs(targetY - transform.position.y) < 0.5f; break;
        }

        if (!use)
        {
            return;
        }

        nextPower = Time.time + powerCooldown;
        bool usingTelekinesis = container.power == Power.Telekinesis;
        input.PressPower();

        if (usingTelekinesis)
        {
            controlsTelekinesis = ball.isOnTelekinesis;
        }
    }
}
