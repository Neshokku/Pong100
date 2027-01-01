using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PaddleInput : MonoBehaviour
{

    private PlayerInput playerInput;

    private bool isCPU;

    [Header("Controls")]
    [SerializeField] private string movementActionName;
    [SerializeField] private string usePowerActionName;

    // Variables
    public Vector2 input { get; private set; } = Vector2.zero;
    public event Action powerKeyPressed;

    private void OnEnable()
    {
        GameManagerController gm = FindFirstObjectByType<GameManagerController>();
        playerInput = gm?.GetPlayerInput();
        playerInput.actions[usePowerActionName].performed += OnPowerUsed;
    }

    private void OnDisable()
    {
        if (playerInput != null)
            playerInput.actions[usePowerActionName].performed -= OnPowerUsed;
    }

    void Update()
    {
        if (!isCPU) input = playerInput.actions[movementActionName].ReadValue<Vector2>();
    }

    public void OnPowerUsed(InputAction.CallbackContext callbackContext) => powerKeyPressed?.Invoke();

    public void SetCPUControl()
    {
        isCPU = true;
        playerInput.actions[usePowerActionName].performed -= OnPowerUsed;
    }

    public void SetCPUInput(float y) => input = new Vector2(0f, y);
    public void PressPower() => powerKeyPressed?.Invoke();
}
