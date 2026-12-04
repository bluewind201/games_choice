using UnityEngine;

namespace ClayClimb
{
    /// <summary>
    /// Every feel value of the climbing course in one asset (Assets/Game/ClimbTuning.asset).
    /// Change a number while the game is playing and it applies on the next frame.
    /// </summary>
    [CreateAssetMenu(menuName = "ClayClimb/Climb tuning")]
    public class ClimbTuning : ScriptableObject
    {
        [Header("암벽 (wall)")]
        [Tooltip("뗀 손이 움직이는 빠르기 배율")] public float handSpeed = 1f;
        [Tooltip("양손으로 몸을 끌어올리는 빠르기")] public float pullSpeed = 120f;
        [Tooltip("발 하나를 옮기는 데 걸리는 시간(초)")] public float footStepTime = 0.16f;
        [Tooltip("정상에서 턱을 넘어 올라서는 시간(초)")] public float ledgeClimbTime = 0.65f;

        [Header("그네·수직 밧줄 (hanging ropes)")]
        [Tooltip("좌우로 흔드는 힘 (스윙 가속도)")] public float swingPump = 520f;
        [Tooltip("밧줄이 제자리로 돌아가려는 힘. 낮을수록 낭창거림")] public float ropeStiffness = 70f;
        [Tooltip("밧줄 흔들림이 잦아드는 정도")] public float ropeDamping = 2.5f;
        [Tooltip("잡은 손 아래로 늘어진 밧줄의 무게감")] public float ropeTailGravity = 14f;

        [Header("수평 외줄 (traverse rope)")]
        [Tooltip("가운데에서 몸무게로 더 처지는 깊이(미터)")] public float travSag = 0.3f;
        [Tooltip("줄의 탄성. 높을수록 팽팽하게 튕김")] public float travSpring = 42f;
        [Tooltip("출렁임이 잦아드는 정도")] public float travDamping = 4.5f;
        [Tooltip("손을 옮길 때 줄이 출렁이는 세기")] public float travStepKick = 1.1f;
        [Tooltip("손을 옮길 때 하체가 흔들리는 각도")] public float travLegSwing = 16f;
        [Tooltip("외줄에서 손 힘이 빠지는 속도 배율 (1 = 시험판 그대로)")] public float travGripScale = 0.8f;

        [Header("카메라 거리 배율")]
        public float camNear = 0.6f;
        public float camSwing = 0.86f;
        public float camMid = 0.72f;
    }
}
