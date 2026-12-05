using UnityEngine;
using UnityEngine.SceneManagement;

namespace ClayClimb
{
    /// <summary>
    /// The way up the Korean mountain, one place after another: the rope bridge, six stretches of walls, races and ropes,
    /// seven shelters and the summit. Hearts and the clock are carried from place to place; a shelter fills the hearts,
    /// and when they run out the climb starts again from the last shelter.
    /// </summary>
    public static class Journey
    {
        public class Place
        {
            public string scene;
            [Tooltip("벽 단계 1..9 (0 = 벽이 아님)")] public int stage; public int variant;
            public string rival, rivalBody;       // a race: who climbs next to the hero
            public string npc, npcBody;           // who waits at the end
            public string[] lines;
            public string shelter;                // the name of the shelter at the end of this place, or null
            public bool summit;
        }
        static Place Wall(int i, int stage, int variant, string npc, string body, params string[] lines) => new Place { scene = $"K{i:00}_Wall{stage}", stage = stage, variant = variant, npc = npc, npcBody = body, lines = lines };
        static Place Race(int i, int stage, int variant, string rival, string body) => new Place { scene = $"K{i:00}_Race{stage}", stage = stage, variant = variant, rival = rival, rivalBody = body };
        static Place Shelter(Place p, string name) { p.shelter = name; return p; }

        public static readonly Place[] Places =
        {
            // ---- the valley: the rope bridge and the lodge
            new Place { scene = "RopeBridge_Greybox", shelter = "계곡 산장", npc = "순자 할머니", npcBody = "sunja",
                lines = new[] { "아이고, 그 흔들다리를 건너왔구나!", "여기 계곡 산장에서 숨 좀 돌리렴. 기운이 가득 찬단다.", "정상으로 가는 길은 저 위 바위벽뿐이란다.", "내가 먼저 올라가 있을 테니 따라와 보렴." } },
            // ---- the first rock, with Sunja
            Wall(1, 1, 0, "순자 할머니", "sunja", "잘 올라왔구나! 처음치고는 제법인걸.", "그런데 젊은 사람이 나보다 앞서 가면 내 맨발 기록이 무너지지!", "다음 벽은 나랑 누가 빠른지 겨뤄 보자꾸나.", "지면 기운이 하나 빠지니 단단히 잡으렴."),
            Race(2, 2, 0, "순자 할머니", "sunja"),
            Shelter(Wall(3, 3, 0, "봉순 이모", "bongsoon", "어서 와, 소나무 쉼터 봉순 이모야.", "여기서 쉬면 기운이 다시 가득 찬단다.", "기운이 다 빠져도 이 쉼터에서 다시 시작하니 걱정 말고.", "다음 벽엔 욕심쟁이 다람쥐가 있으니 조심해!"), "소나무 쉼터"),
            // ---- the squirrel's toll
            Wall(4, 1, 1, "다람쥐 도토", "doto", "찍찍! 이 길은 도토리 통행세를 내야 지나간다!", "도토리가 없다고? 그럼 나랑 벽 타기 내기다.", "나보다 먼저 오르면 통행세는 면제!", "지면 기운 하나를 내놓는 거다, 찍!"),
            Race(5, 2, 1, "도토", "doto"),
            Shelter(Wall(6, 3, 1, "매점 덕만 씨", "deokman", "어서 오세요, 약수터 매점 덕만입니다!", "약수 한 바가지 드시면 기운이 가득 찹니다.", "기운이 다 빠지면 이 쉼터에서 다시 시작해요.", "이 뒤로는 밧줄 길입니다. 줄을 놓치지 마세요!"), "약수터 쉼터"),
            // ---- the ropes
            new Place { scene = "ClimbCourse", shelter = "밧줄 쉼터", npc = "나무꾼 아저씨", npcBody = "woodcutter",
                lines = new[] { "허허, 그 밧줄 길을 다 건너왔구먼.", "그 줄은 내가 매어 둔 거라네. 튼튼하지?", "여기 밧줄 쉼터에서 숨 돌리면 기운이 가득 찬다네.", "위쪽 벽은 바람이 세다네. 바람이 올 땐 두 손으로 버티게." } },
            // ---- the windy rock, with the vlogger
            Wall(8, 4, 0, "브이로거 준표", "junpyo", "안녕하세요, 산 타는 브이로거 준표입니다!", "방금 바람 버티는 장면, 그림이 정말 좋던데요?", "조회수 나오게 다음 벽은 저랑 붙어 주세요!", "지면 하트 하나 빠지는 거, 아시죠?"),
            Race(9, 5, 0, "준표", "junpyo"),
            Shelter(Wall(10, 6, 0, "김 부장", "manager_kang", "아이고 무릎이야... 나는 김 부장이라고 하네.", "여기 바람 쉼터에서 쉬면 기운이 가득 차지.", "기운이 다 빠지면 이 쉼터에서 다시 시작하게.", "위에는 철봉 좀 한다는 양반이 버티고 있어. 추월당하는 걸 못 참더군."), "바람 쉼터"),
            // ---- the proud uncle
            Wall(11, 4, 1, "철봉 아저씨", "uncle", "어이, 젊은 친구! 내 앞으로 추월은 안 되지.", "단톡방에서 내 체면이 있는데 말이야.", "다음 벽에서 정정당당하게 붙어 보세.", "지면 기운 하나, 알지?"),
            Race(12, 5, 1, "철봉 아저씨", "uncle"),
            Shelter(Wall(13, 6, 1, "선녀 언니", "fairy", "어머, 여기까지 올라온 사람은 오랜만이에요.", "구름 쉼터에서 쉬어 가면 기운이 가득 차요.", "기운이 다 빠지면 이 쉼터에서 다시 시작해요.", "위쪽은 바위가 머리 위로 튀어나와 있어요. 발 디딜 곳이 없으니 팔 힘을 아끼세요."), "구름 쉼터"),
            // ---- the overhanging rock, with the rescue ranger and the goblin
            Wall(14, 7, 0, "구조대 강 대원", "rescue_kang", "산악 구조대 강 대원입니다.", "튀어나온 바위를 넘으셨군요. 실력이 좋으십니다.", "다음 벽은 저와 함께 오르며 실력을 확인하겠습니다.", "먼저 오르시면 정상 가는 길을 열어 드리죠."),
            Race(15, 8, 0, "강 대원", "rescue_kang"),
            Shelter(Wall(16, 7, 1, "도깨비", "goblin", "으하하! 여기는 정상 밑 대피소, 나는 이 산 도깨비다.", "쉬어 가면 기운이 가득 찬다. 기운이 다 빠지면 여기서 다시 시작이고.", "정상에 가려면 나랑 마지막 내기를 해야지!", "씨름 대신 벽 타기다. 나보다 먼저 올라 보거라!"), "정상 밑 대피소"),
            Race(17, 8, 1, "도깨비", "goblin"),
            // ---- the summit
            new Place { scene = "K18_Wall9", stage = 9, variant = 0, summit = true, npc = "산신령", npcBody = "mountain_spirit",
                lines = new[] { "허허허, 맨손으로 여기까지 올랐구나.", "다리도, 바람도, 튀어나온 바위도 다 이겨 냈으니 장하다.", "산에서 만난 이들이 모두 축하하러 왔느니라.", "자, 정상 사진 한 장 찍자꾸나. 김치!" } },
        };

        /// <summary>Hearts left on the way; 0 = start the next place with full hearts.</summary>
        public static int hearts;
        /// <summary>Seconds of play since the bridge.</summary>
        public static float time;
        /// <summary>The way walks itself (talks go on, flags lead to the next place): for the automatic test and for demos.</summary>
        public static bool auto;

        public static int IndexOf(string scene) { for (int i = 0; i < Places.Length; i++) if (Places[i].scene == scene) return i; return -1; }
        static int At => IndexOf(SceneManager.GetActiveScene().name);
        public static Place Here { get { int i = At; return i >= 0 ? Places[i] : null; } }
        public static bool OnTheWay => At >= 0;
        public static bool HasNext { get { int i = At; return i >= 0 && i + 1 < Places.Length; } }
        public static bool AtSummit => At == Places.Length - 1;
        public static void Next() { if (HasNext) SceneManager.LoadScene(Places[At + 1].scene); }
        public static void Restart() { hearts = 0; time = 0; SceneManager.LoadScene(Places[0].scene); }
        /// <summary>Where the climb starts again from this place: the place right after the last shelter passed.</summary>
        public static string ShelterFor(string scene)
        {
            int i = IndexOf(scene); if (i <= 0) return scene;
            for (int j = i - 1; j >= 0; j--) if (Places[j].shelter != null) return Places[j + 1].scene;
            return Places[0].scene;
        }
        /// <summary>The shelter behind this place (its name), for messages.</summary>
        public static string ShelterNameFor(string scene)
        {
            int i = IndexOf(scene); for (int j = i - 1; j >= 0; j--) if (Places[j].shelter != null) return Places[j].shelter;
            return "";
        }
        /// <summary>Out of hearts. True = another place is being loaded.</summary>
        public static bool BackToShelter()
        {
            hearts = 0;
            string now = SceneManager.GetActiveScene().name, to = ShelterFor(now);
            if (IndexOf(now) < 0 || to == now) return false;
            SceneManager.LoadScene(to); return true;
        }
        public static string Clock(float t) => Mathf.FloorToInt(t / 60) + ":" + Mathf.FloorToInt(t % 60).ToString("00");
    }
}
