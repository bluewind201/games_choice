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
        [Tooltip("정상에서 턱을 넘어 올라서는 시간(초)")] public float ledgeClimbTime = 1.1f;
        [Tooltip("홀드를 잡은 손이 돌 중심보다 얼마나 위에 놓이는지 (돌 반높이의 배수)")] public float handOnHoldUp = 0.7f;
        [Tooltip("홀드를 잡은 손이 벽에서 얼마나 앞으로 나오는지 (m)")] public float handOnHoldOut = 0.1f;

        [Header("밧줄 공통 (물리엔진: 마디 강체 + 관절)")]
        [Tooltip("좌우로 흔드는 힘 (스윙 가속도)")] public float swingPump = 520f;
        [Tooltip("밧줄 마디 하나의 무게(kg). 무거울수록 묵직하게 늘어짐")] public float ropeSegMass = 0.12f;
        [Tooltip("밧줄 흔들림이 잦아드는 정도 (공기 저항)")] public float ropeDamping = 0.5f;
        [Tooltip("밧줄이 꺾이지 않고 버티는 뻣뻣함. 0이면 실처럼 낭창거림")] public float ropeBend = 0.3f;
        [Tooltip("아무도 잡지 않은 밧줄을 규칙상 위치로 끌어오는 힘")] public float ropeGuide = 60f;

        [Header("수평 외줄 (traverse rope)")]
        [Tooltip("줄 끝 고정부의 탄성(N/m). 낮을수록 몸무게에 더 처지고 크게 출렁임")] public float travElasticity = 900f;
        [Tooltip("출렁임이 잦아드는 정도")] public float travDamping = 14f;
        [Tooltip("줄에 실리는 몸무게(N). 클수록 깊게 처짐")] public float heroWeight = 26f;
        [Tooltip("손을 옮길 때 줄을 아래로 치는 세기")] public float travStepKick = 1.2f;
        [Tooltip("손을 옮길 때 하체가 흔들리는 각도")] public float travLegSwing = 12f;
        [Tooltip("외줄에서 손 힘이 빠지는 속도 배율 (1 = 시험판 그대로)")] public float travGripScale = 0.8f;

        [Header("카메라 거리 배율")]
        public float camNear = 0.6f;
        public float camSwing = 0.86f;
        public float camMid = 0.72f;
    }
}
