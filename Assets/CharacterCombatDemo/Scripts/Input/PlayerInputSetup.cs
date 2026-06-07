using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

namespace CharacterController.Input
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInput))]
    public class PlayerInputSetup : MonoBehaviour
    {
        [Tooltip("Resources altinda yuklenecek InputActionAsset yolu (uzantisiz).")]
        [SerializeField] private string resourcesAssetPath = "GameInput";
        [Tooltip("Baslangicta aktif edilecek action map adi.")]
        [SerializeField] private string defaultActionMap = "Gameplay";

        private PlayerInput _playerInput;

        private void Awake()
        {
            _playerInput = GetComponent<PlayerInput>();

            var loadedAsset = Resources.Load<InputActionAsset>(resourcesAssetPath);
            if (loadedAsset == null)
            {
                Debug.LogError($"InputActionAsset not found at Resources/{resourcesAssetPath}.inputactions", this);
                enabled = false;
                return;
            }

            _playerInput.actions = loadedAsset;

            _playerInput.notificationBehavior = PlayerNotifications.InvokeCSharpEvents;
            _playerInput.defaultActionMap = defaultActionMap;
        }

        private IEnumerator Start()
        {
            yield return null;
            EnsureInputReady();
        }

        private void EnsureInputReady()
        {
            if (_playerInput == null || _playerInput.actions == null)
            {
                return;
            }

            if (!_playerInput.inputIsActive)
            {
                _playerInput.ActivateInput();
            }

            if (_playerInput.actions.FindActionMap(defaultActionMap, false) != null)
            {
                _playerInput.SwitchCurrentActionMap(defaultActionMap);
            }
        }
    }
}
