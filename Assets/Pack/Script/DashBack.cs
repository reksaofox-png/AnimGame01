using UnityEngine;

public class DashBack : MonoBehaviour
{
    public float dashDistance = 5f; // Дистанция рывка
    public float dashDuration = 0.2f; // Длительность рывка
    public AnimationCurve dashCurve; // Кривая для плавности рывка

    private bool isDashing = false;
    private float dashTimer = 0f;
    private Vector3 dashDirection;
    private Vector3 startPosition;
    private Animator animator;

    void Start()
    {
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.C) && !isDashing) // Пример: рывок по нажатию пробела
        {
            StartDash();
        }

        if (isDashing)
        {
            dashTimer += Time.deltaTime;

            float progress = dashTimer / dashDuration;
            float curveValue = dashCurve.Evaluate(progress);

            transform.position = startPosition + dashDirection * curveValue * dashDistance;

            if (dashTimer >= dashDuration)
            {
                isDashing = false;
                animator.SetBool("IsDashing", false); // Останавливаем анимацию рывка
            }
        }
    }

    void StartDash()
    {
        isDashing = true;
        dashTimer = 0f;
        dashDirection = -transform.forward; // Рывок назад
        startPosition = transform.position;

        animator.SetBool("IsDashing", true); // Запускаем анимацию рывка
    }
}
