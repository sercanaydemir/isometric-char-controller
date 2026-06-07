using UnityEngine;

namespace CharacterController.Input
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(GameInputReader))]
    public class HeroLocomotionAnimator : MonoBehaviour
    {
        [Tooltip("Animator'da locomotion blend tree'yi suren float parametre adi.")]
        [SerializeField] private string speedParameterName = "Speed";
        [Tooltip("Yurume durumunda parametreye yazilacak maksimum hiz degeri.")]
        [SerializeField] private float walkMaxSpeedValue = 1f;
        [Tooltip("Kosu durumunda parametreye yazilacak maksimum hiz degeri.")]
        [SerializeField] private float runMaxSpeedValue = 1f;
        [Tooltip("Speed parametresi gecis yumusatma suresi (saniye).")]
        [SerializeField] private float speedDampTime = 0.13f;

        private Animator _animator;
        private GameInputReader _inputReader;
        private int _speedHash;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _inputReader = GetComponent<GameInputReader>();
            _speedHash = Animator.StringToHash(speedParameterName);

            if (_animator == null || _inputReader == null)
            {
                enabled = false;
            }
        }

        private void Update()
        {
            var moveMagnitude = Mathf.Clamp01(_inputReader.Move.magnitude);
            var maxSpeedValue = _inputReader.SprintHeld ? runMaxSpeedValue : walkMaxSpeedValue;
            var targetSpeed = moveMagnitude * maxSpeedValue;

            _animator.SetFloat(_speedHash, targetSpeed, speedDampTime, Time.deltaTime);
        }
    }
}
