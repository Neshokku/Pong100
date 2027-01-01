using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

public class BallController : MonoBehaviour
{
    // Base
    private float originalBallAlpha;
    private float originalGreenAuraAlpha;
    public int doubleSpeedStacks { get; private set; }
    private Dictionary<Power, int> powerBounceStacks = new Dictionary<Power, int>();

    [SerializeField] private float initialSpeed = 6.0f;
    [SerializeField] private float maxInitialSpeed = 8.0f;
    [SerializeField] private float initialSpeedIncremental = 0.5f;
    private float speed;
    [SerializeField] private float onCollisionSpeedAdd = 0.2f;
    [SerializeField] private float maxSpeed = 10.0f;
    [SerializeField] private float intangibilityTimeOnHit = 0.8f;

    [Header("Limits")]
    [SerializeField] private float right = 9.0f;
    [SerializeField] private float left = -9.0f;
    [SerializeField] private float up = 5.0f;
    [SerializeField] private float down = -5.0f;

    // Non Assignables
    public Vector2 direction { get; private set; }
    public bool isOutside { get; private set; } = false;
    private int intangibleStacks = 0;
    private int lastOut = 0;

    public bool isOnTelekinesis { get; private set; } = false;
    public event Action bouncedOnPaddle;
    public event Action startDoublePoints;
    public event Action stopDoublePoints;

    [Header("References")]
    [SerializeField] SpriteRenderer spriteRenderer;
    [SerializeField] GameObject greenAura;

    // Component References
    private SpriteRenderer greenAuraRenderer;
    private Rigidbody2D rb;
    private BoxCollider2D boxCollider;
    private GameManagerController gm;
    public GameObject lastPlayerHit { get; private set; }
    [Header("Sounds")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip pointSound;
    [SerializeField] private AudioClip bounceSound;
    [SerializeField] private AudioClip invisibilitySound;
    [SerializeField] private AudioClip strongBounceSound;

    [Header("VFX")]
    [SerializeField] private GameObject wallParticles;
    [SerializeField] private float bounceShakeDuration = 0.1f;
    [SerializeField] private float minBounceShakeMagnitude = 0.05f;
    [SerializeField] private float maxBounceShakeMagnitude = 0.2f;

    void Start()
    {
        originalBallAlpha = spriteRenderer.color.a;
        greenAuraRenderer = greenAura.GetComponent<SpriteRenderer>();
        originalGreenAuraAlpha = greenAuraRenderer.color.a;

        rb = GetComponent<Rigidbody2D>();
        RandomizeDirection();
        speed = initialSpeed;
        isOutside = false;
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        boxCollider = GetComponent<BoxCollider2D>();
        gm = FindFirstObjectByType<GameManagerController>();
    }

    private void OnEnable()
    {
        bouncedOnPaddle += HandleBounce;
    }
    private void OnDisable()
    {
        bouncedOnPaddle -= HandleBounce;
    }

    // randomizes the direction of the ball
    private void RandomizeDirection()
    {
        if (lastOut == 0) lastOut = UnityEngine.Random.value > 0.5 ? 1 : -1;
        float horizontalDir = -lastOut;

        float angle = UnityEngine.Random.Range(-45f, 45f);

        float rad = angle * Mathf.Deg2Rad;
        direction = new Vector2(
            Mathf.Cos(rad) * horizontalDir,
            Mathf.Sin(rad)
        ).normalized;
    }

    private void Update()
    {

        if (transform.position.x > right && !isOutside)
        {
            lastOut = 1;
            gm?.AddScoreToPlayer1(1);
            isOutside = true;
            OnBallGoal();
        }

        if (transform.position.x < left && !isOutside)
        {
            lastOut = -1;
            gm?.AddScoreToPlayer2(1);
            isOutside = true;
            OnBallGoal();
        }

        if (transform.position.y + boxCollider.size.y / 2 > up && Mathf.Sign(direction.y) > 0)
        {
            direction = new Vector2(direction.x, direction.y * -1);
            if (!isOutside)
            {
                audioSource.PlayOneShot(bounceSound);
            }
            SpawnBounceParticles(0.0f, boxCollider.size.y / 2, 180.0f);
            BounceShake();

        }

        if (transform.position.y - boxCollider.size.y / 2 < down && Mathf.Sign(direction.y) < 0)
        {
            direction = new Vector2(direction.x, direction.y * -1);
            if (!isOutside)
            {
                audioSource.PlayOneShot(bounceSound);
            }
            SpawnBounceParticles(0.0f, -boxCollider.size.y / 2, 0.0f);
            BounceShake();
        }
    }

    private void OnBallGoal()
    {
        gm?.ResetDoublePoints();
        audioSource.PlayOneShot(pointSound, 2.0f);
        ResetInvisibility();
        initialSpeed = Mathf.Clamp(initialSpeed + initialSpeedIncremental, 0.0f, maxInitialSpeed);
        Invoke(nameof(ResetBall), 1.2f);
    }

    private void BounceShake()
    {
        float magnitude = Mathf.LerpUnclamped(minBounceShakeMagnitude, maxBounceShakeMagnitude, speed / maxSpeed);
        Debug.Log("Bounce Shake Magnitude: " + magnitude);
        ShakeCamera(bounceShakeDuration, magnitude);
    }

    private void ShakeCamera(float duration, float magnitude)
    {
        if (isOutside) return;
        CameraShake cmrShk = FindFirstObjectByType<CameraShake>();
        if (cmrShk != null) cmrShk.StartShake(duration, magnitude);
    }

    private void SpawnBounceParticles(float xOffset, float yOffset, float zRotation)
    {
        Vector3 position = transform.position + new Vector3(xOffset, yOffset, 0f);
        var ps = Instantiate(wallParticles, position, Quaternion.Euler(0f, 0f, zRotation)).GetComponent<ParticleSystem>();

        var main = ps.main;
        main.startColor = new Color(spriteRenderer.color.r, spriteRenderer.color.g, spriteRenderer.color.b);
    }

    private void ResetBall()
    {
        if (!gm.gameUp) return;

        transform.position = Vector2.zero;
        speed = initialSpeed;
        isOutside = false;
        spriteRenderer.color = Color.white;
        lastPlayerHit = null;
        ResetDoubleSpeed();
        RandomizeDirection();
    }

    void FixedUpdate()
    {
        rb.MovePosition((Vector2)transform.position + (direction.normalized * speed * (doubleSpeedStacks > 0 ? 1.3f : 1.0f) * Time.fixedDeltaTime));
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Paddle") && !(IsIntangible() && collision.gameObject == lastPlayerHit))
        {
            float hitPoint = transform.position.y - collision.transform.position.y;
            float paddleHeight = collision.collider.bounds.size.y;
            float normalizedHitPoint = hitPoint / (paddleHeight / 2);

            direction = new Vector2(
                transform.position.x > 0 ? -1 : 1,
                normalizedHitPoint
            ).normalized;

            if (speed < maxSpeed)
                speed += onCollisionSpeedAdd;

            PlayerController playerController = collision.gameObject.GetComponent<PlayerController>();
            if (playerController != null)
            {
                Color color = playerController.GetColor();
                spriteRenderer.color = new(color.r, color.g, color.b, spriteRenderer.color.a);
            }

            SpawnBounceParticles(Mathf.Sign(direction.x) * boxCollider.size.x / 2, 0.0f, Mathf.Sign(direction.x) > 0 ? -90.0f : 90.0f);
            BounceShake();

            lastPlayerHit = collision.gameObject;

            IntangibleForSeconds(intangibilityTimeOnHit);

            bouncedOnPaddle?.Invoke();
        }

        audioSource.PlayOneShot(bounceSound);
        audioSource.PlayOneShot(strongBounceSound, Mathf.Lerp(0.0f, 1.5f, speed / maxSpeed));
    }

    public void SetDirection(Vector2 dir)
    {
        this.direction = dir;
    }

    public void SetPosition(Vector2 pos)
    {
        transform.position = pos;
    }

    public void IntangibleForSeconds(float seconds)
    {
        StartCoroutine(IntangibleForSecondsRoutine(seconds));
    }

    public void RemoveIntangibility()
    {
        intangibleStacks = 0;
    }

    private bool IsIntangible() { return intangibleStacks > 0; }

    private IEnumerator IntangibleForSecondsRoutine(float seconds)
    {
        intangibleStacks++;
        yield return new WaitForSeconds(seconds);
        if (intangibleStacks > 0) intangibleStacks--;
    }

    private void HandleBounce()
    {
        if (powerBounceStacks.Count <= 0) return;

        List<Power> endingPowers = new List<Power>();

        foreach (var key in powerBounceStacks.Keys.ToList())
        {
            Debug.Log(key + " Stacks: " + powerBounceStacks[key]);
            powerBounceStacks[key]--;
            if (powerBounceStacks[key] <= 0) {
                endingPowers.Add(key);
                powerBounceStacks.Remove(key);
            }
        }

        if (endingPowers.Count <= 0) return;

        if (endingPowers.Contains(Power.Invisibility))
        {
            ResetInvisibility();
        }
        if (endingPowers.Contains(Power.Double))
        {
            ResetDoubleSpeed();
            stopDoublePoints.Invoke();
        }
    }
    private void StartInvisibility()
    {
        StartCoroutine(FadeOutRoutine());
    }
    private void ResetInvisibility()
    {
        RemoveModifier(Power.Invisibility);
        StartCoroutine(FadeInRoutine());
    }

    private void RemoveModifier(Power power)
    {
        if (powerBounceStacks.ContainsKey(power)) powerBounceStacks.Remove(power);
    }

    public void AddBounceDependantModifiier(Power power, int durationInBounces)
    {
        if (durationInBounces <= 0) return;

        if (powerBounceStacks.ContainsKey(power))
        {
            int currentStacks = powerBounceStacks[power];
            int newStacks = currentStacks + durationInBounces;
            powerBounceStacks[power] = newStacks;
        } else {
            powerBounceStacks[power] = durationInBounces;

            if (power == Power.Invisibility)
            {
                StartInvisibility();
            }
        }

        if (power == Power.Double)
        {
            greenAura.SetActive(true);
            startDoublePoints.Invoke();
            doubleSpeedStacks++;
        }
    }

    public bool CheckForPower(Power power)
    {
        return powerBounceStacks.ContainsKey(power);
    }

    private void ResetDoubleSpeed()
    {
        RemoveModifier(Power.Double);
        doubleSpeedStacks = 0;
        greenAura.SetActive(false);
    }

    private IEnumerator FadeInRoutine()
    {
        float fadeTime = 0.3f;

        float t = 0.0f;

        float initialAlpha = spriteRenderer.color.a;
        float initialGreenAuraAlpha = greenAuraRenderer.color.a;
        float endAlpha = originalBallAlpha;
        float endGreenAuraAlpha = originalGreenAuraAlpha;

        while (t < fadeTime)
        {
            t += Time.deltaTime;
            spriteRenderer.color = new(spriteRenderer.color.r, spriteRenderer.color.g, spriteRenderer.color.b, Mathf.Lerp(initialAlpha, endAlpha, t / fadeTime));
            greenAuraRenderer.color = new(greenAuraRenderer.color.r, greenAuraRenderer.color.g, greenAuraRenderer.color.b, Mathf.Lerp(initialGreenAuraAlpha, endGreenAuraAlpha, t / fadeTime));
            yield return null;
        }
    }

    private IEnumerator FadeOutRoutine()
    {
        float fadeTime = 0.3f;

        float t = 0.0f;

        float initialAlpha = spriteRenderer.color.a;
        float initialGreenAuraAlpha = greenAuraRenderer.color.a;
        float endAlpha = 0.0f;
        float endGreenAuraAlpha = 0.0f;

        while (t < fadeTime)
        {
            t += Time.deltaTime;
            spriteRenderer.color = new(spriteRenderer.color.r, spriteRenderer.color.g, spriteRenderer.color.b, Mathf.Lerp(initialAlpha, endAlpha, t / fadeTime));
            greenAuraRenderer.color = new(greenAuraRenderer.color.r, greenAuraRenderer.color.g, greenAuraRenderer.color.b, Mathf.Lerp(initialGreenAuraAlpha, endGreenAuraAlpha, t / fadeTime));
            yield return null;
        }
    }

    public void ApplyRatioFix() 
    {
        float ratioMultiplier = 11.0f / 14.0f;

        initialSpeed *= ratioMultiplier;
        maxSpeed *= ratioMultiplier;
        onCollisionSpeedAdd *= ratioMultiplier;
    }


    public void TelekinesisBind(Transform playerToFollow, TelekinesisOverlay overlay, GameObject telekinesisSignal, int durationInBounces)
    {
        AddBounceDependantModifiier(Power.Telekinesis, durationInBounces);
        StartCoroutine(TelekinesisRoutine(playerToFollow, overlay, telekinesisSignal));
    }

    private IEnumerator TelekinesisRoutine(Transform playerToFollow, TelekinesisOverlay overlay, GameObject telekinesisSignal)
    {
        isOnTelekinesis = true;

        while (CheckForPower(Power.Telekinesis) && !isOutside) {

            float telekinesisStrength = speed / 3f;

            Vector2 newDirection = Vector2.zero;
            float tolerance = 0.5f;

            if (transform.position.y < playerToFollow.position.y)
            {
                newDirection = new Vector2(direction.x, direction.y + telekinesisStrength * Time.deltaTime).normalized;
            } else
            {
                newDirection = new Vector2(direction.x, direction.y - telekinesisStrength * Time.deltaTime).normalized;
            }

            if (Mathf.Abs(transform.position.y - playerToFollow.position.y) <= tolerance) newDirection.y = 0;

            if (Mathf.Abs(newDirection.y) > Mathf.Abs(newDirection.x)) newDirection = new Vector2(newDirection.x, Mathf.Abs(newDirection.x) * Mathf.Sign(newDirection.y)).normalized;
            direction = newDirection;

            yield return null;
        }

        RemoveModifier(Power.Telekinesis);
        isOnTelekinesis = false;
        Destroy(telekinesisSignal);

        if (isOutside) {
            Destroy(overlay.gameObject);
        }
        else {
            overlay.FadeOut();
        }
        
    }
}
