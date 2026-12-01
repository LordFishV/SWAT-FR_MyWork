using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Health))]
public class Player : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerCharacter playerCharacter;
    [SerializeField] private PlayerCamera playerCamera;
    [SerializeField] private CameraSpring cameraSpring;
    [SerializeField] private CameraLean cameraLean;
    [SerializeField] private Health health;

    [Header("Weapons")]
    [SerializeField] private WeaponManager weapons;
    [SerializeField] private HUDController hud;
    [SerializeField] private MenuController menu;
    [SerializeField] private PlayerCommand playerCommand;
    [SerializeField] private Blindable blindable;   // on the Player, flashbangs blind this
    [SerializeField] private Camera viewCamera;     // the Main Camera, for aim zoom
    [SerializeField] private float hipFov = 80f;
    [SerializeField] private float fovResponse = 15f;

    private PlayerInputActions _inputActions;

    void Start() {
        Cursor.lockState = CursorLockMode.Locked;

        playerCharacter.Initilise();
        playerCamera.Initilise(playerCharacter.GetCameraAnchor());

        cameraSpring.Initilise();
        cameraLean.Initilise();

        weapons.Initialise();

        if (hud != null) {
            hud.Initialise();
            hud.BuildGadgetList(weapons.Gadgets);
        }
    }

    private void OnEnable() {
        _inputActions = new PlayerInputActions();
        _inputActions.Enable();
    }
    private void OnDisable() => _inputActions.Disable();
    private void OnDestroy() => _inputActions.Dispose();

    void Update() {

        if (health != null && health.IsDead) {
            menu.FailMission(0,0,0,0);
            return;   // if dead, ignore all input
        }

        PlayerInputActions.GameplayActions input = _inputActions.Gameplay;
        float deltaTime = Time.deltaTime;

        Transform cameraAnchor = playerCharacter.GetCameraAnchor();
        CharacterState state = playerCharacter.GetState();

        PlayerInput playerInput = new PlayerInput {
            LookRotation = playerCamera.transform.rotation,
            Move = input.Move.ReadValue<Vector2>(),
            Look = input.Look.ReadValue<Vector2>(),
            Interact = input.Interact.WasPressedThisFrame(),
            Run = ReadButton(input.Run),
            Crouch = ReadButton(input.Crouch),

            FirePressed = input.Fire.WasPressedThisFrame(),
            FireHeld = input.Fire.IsPressed(),
            Aim = input.Aim.IsPressed(),
            Reload = input.Reload.WasPressedThisFrame()
        };

        playerCamera.UpdateRotation(playerInput);
        playerCamera.UpdatePosition(cameraAnchor);
        cameraSpring.UpdateCameraSpring(deltaTime, cameraAnchor.up);
        cameraLean.UpdateLean(deltaTime, state.Acceleration, cameraAnchor.up);

        playerCharacter.UpdateInput(playerInput);
        playerCharacter.UpdateBody(deltaTime);
        playerCharacter.UpdateInteract(playerCamera);

        // Weapons run after the camera so shots use this frame's look direction
        if (input.EquipPrimary.WasPressedThisFrame())
            weapons.SelectPrimary();
        if (input.EquipSecondary.WasPressedThisFrame())
            weapons.SelectSecondary();
        if (input.CycleGadget.WasPressedThisFrame()) {
            bool holdingGadget = weapons.CurrentGadgetIndex >= 0;

            if (holdingGadget)
                weapons.CycleGadget();     // next gadget
            else
                weapons.SelectGadget();    // back to the last one

            if (hud != null)
                hud.ShowGadgetSelection(weapons.CurrentGadgetIndex);
        }

        weapons.UpdateWeapons(playerInput, playerCamera.transform);
        UpdateHud(playerInput);

        // Police command or arrest surrendered enemy
        if (playerCommand != null && input.Command.WasPressedThisFrame())
            playerCommand.Command(playerCamera.transform);

        // Zoom follows how far the current gun is aimed
        UpdateFov(deltaTime);

#if UNITY_EDITOR
        if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame) {
            var ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit))
                Teleport(hit.point);
        }
#endif
    }

    // Reads everything a button did this frame
    private static ButtonState ReadButton(InputAction action) {
        return new ButtonState {
            Pressed = action.WasPressedThisFrame(),
            Held = action.IsPressed(),
            Released = action.WasReleasedThisFrame()
        };
    }

    private bool _wasReloading;

    /// <summary>Shows the reload panel when a reload starts and keeps the gadget counts up to date</summary>
    /// <param name="input">The player input struct</param>
    private void UpdateHud(PlayerInput input) {
        if (hud == null)
            return;

        // White-out from flashbangs
        hud.SetBlindAmount(blindable != null ? blindable.Intensity : 0f);

        if (weapons.Current is Gun gun) {
            int capacity = gun.Data.magazineSize;

            if (gun.IsReloading && !_wasReloading) {
                hud.ShowReloadUI(gun.AmmoInMag, capacity, gun.Data.ammoType);
            }
            else if (!gun.IsReloading && _wasReloading) {
                // Once reload is finished, show the new count, then hide it
                hud.UpdateReloadAmmo(gun.AmmoInMag, capacity);
                hud.HideReloadUIAfterDelay();
            }

            _wasReloading = gun.IsReloading;
        }
        else if (_wasReloading) {
            // Switched away mid-reload, which hides the HUD and cancels it
            hud.HideReloadUI();
            _wasReloading = false;
        }

        // A throw uses up a charge, so refresh the counts and show the bar
        int gadgetIndex = weapons.CurrentGadgetIndex;
        if (input.FirePressed && gadgetIndex >= 0) {
            hud.UpdateGadgetCounts(weapons.Gadgets);
            hud.ShowGadgetSelection(gadgetIndex);
        }
    }

    private void UpdateFov(float deltaTime) {
        if (viewCamera == null)
            return;

        // Blend between the hip FOV and the gun's aim FOV by how far it is aimed
        float targetFov = hipFov;
        if (weapons.Current is Gun gun)
            targetFov = Mathf.Lerp(hipFov, gun.Data.aimFov, gun.AimAmount);

        viewCamera.fieldOfView = Mathf.Lerp(viewCamera.fieldOfView, targetFov, 1f - Mathf.Exp(-fovResponse * deltaTime));
    }

    public void Teleport(Vector3 position) =>
        playerCharacter.SetPosition(position);
}
