using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ClayClimb
{
    /// <summary>
    /// The way up the Korean mountain. It is told in stretches that all go the same way: a climb (the rope bridge, one of
    /// six big walls, the rope course) ends at a shelter, where someone proposes a bet for a silly reason; the bet is one
    /// small game, played once; then the hero rests at the same shelter. Whoever wins the bet gets something odd to wear
    /// and goes straight on; whoever loses is sent round by a harder side path. People met early come back later for a
    /// rematch. Hearts and the clock are carried from place to place; out of hearts means back to the last shelter.
    /// </summary>
    public static class Journey
    {
        public class Place
        {
            public string scene;
            [Tooltip("wall, race, bridge, ropes, stairs, log, stones, shelter")] public string kind = "wall";
            [Tooltip("내기용 낮은 벽 단계 1..9 (0 = 아님)")] public int stage; public int variant;
            [Tooltip("큰 벽 1..6 (0 = 아님)")] public int tall;
            [Tooltip("샛길 미션의 어려움 (1 = 쉬움)")] public float difficulty = 1f;
            public string rival, rivalBody;       // a race: who goes next to the hero
            public string npc, npcBody;           // who waits at the end
            public string[] lines;
            public string shelter;                // a shelter: its name
            public string look;                   // a shelter: whose things stand around (the keeper's body key), when the one who talks is a visitor
            public bool summit;
            public string title;                  // what the player reads at the top of a side-path mission
            // ---- bets
            public bool bet;                      // played once: the result decides the way on
            public bool noFall;                   // log and stones: the bet is won only by crossing without falling in
            public string item, itemName;         // what the winner wears from then on
            public bool after;                    // the second visit to a shelter: the bet is over, now the talk about it and the rest
            public string[] win, lose;            // after: what is said to a winner, to a loser
            public bool detour;                   // only walked by the one who lost the bet before it
            public string rematchOf;              // a shelter: the scene of an earlier bet against the same person
            public string[] linesIfLost;          // ... and what they say when the hero lost that one
        }
        static int n;
        static string Name(string what) => $"K{n++:00}_{what}";
        static Place Tall(int tall) => new Place { scene = Name("Tall" + tall), tall = tall };
        static Place Race(int stage, int variant, string rival, string body) => new Place { scene = Name("Race" + stage), kind = "race", stage = stage, variant = variant, rival = rival, rivalBody = body };
        static Place Stairs(float diff, string rival, string body, string title, string intro) => new Place { scene = Name("Stairs"), kind = "stairs", difficulty = diff, rival = rival, rivalBody = body, title = title, lines = new[] { intro } };
        static Place Log(float diff, string title) => new Place { scene = Name("Log"), kind = "log", difficulty = diff, title = title };
        static Place Stones(float diff, string title) => new Place { scene = Name("Stones"), kind = "stones", difficulty = diff, title = title };
        static Place Rest(string name, string npc, string body, params string[] lines) => new Place { scene = Name("Shelter"), kind = "shelter", shelter = name, npc = npc, npcBody = body, lines = lines, title = name };
        static Place Fixed(Place p) { n++; return p; }
        static Place Bet(Place p, string item, string itemName, bool noFall = false) { p.bet = true; p.item = item; p.itemName = itemName; p.noFall = noFall; return p; }
        static Place Detour(Place p) { p.detour = true; return p; }
        static Place Rematch(Place p, string look, string[] ifLost) { p.look = look; p.linesIfLost = ifLost; return p; }
        static string[] L(params string[] s) => s;
        /// <summary>One stretch after its climb: the shelter, the bet, the shelter again, and the way round for the loser.</summary>
        static Place[] Stop(Place shelter, Place bet, string[] win, string[] lose, Place detour)
        {
            var again = new Place { scene = shelter.scene, kind = "shelter", shelter = shelter.shelter, npc = shelter.npc, npcBody = shelter.npcBody, look = shelter.look, title = shelter.title + " · 휴식", after = true, win = win, lose = lose, lines = win };
            return detour != null ? new[] { shelter, bet, again, Detour(detour) } : new[] { shelter, bet, again };
        }
        static Place[] Way(params object[] parts)
        {
            var list = new List<Place>();
            foreach (var p in parts) { if (p is Place one) list.Add(one); else list.AddRange((Place[])p); }
            // a rematch is against whoever the hero raced in the last bet with the same body
            for (int i = 0; i < list.Count; i++)
                if (list[i].linesIfLost != null && !list[i].after)
                    for (int j = i - 1; j >= 0; j--) if (list[j].bet && list[j].rivalBody == list[i].npcBody) { list[i].rematchOf = list[j].scene; break; }
            return list.ToArray();
        }

        public static readonly Place[] Places = Way(
            // ---- the trailhead: the stair bet with the pull-up uncle (how this game began)
            Bet(Stairs(1f, "철봉 아저씨", "uncle", "등산로 입구 · 계단 내기", "철봉 아저씨: 어이 젊은 친구! 저 계단 끝까지 누가 먼저 가나 내기할까? 이기면 내 땀수건을 주지!"), "towel", "아저씨의 땀수건"),
            // ---- the valley: over the rope bridge; Sunja waits at the far end and leads on to her lodge
            Fixed(new Place { scene = "RopeBridge_Greybox", kind = "bridge", npc = "순자 할머니", npcBody = "sunja",
                lines = L("아이고, 그 흔들다리를 건너왔구나!", "나는 계곡 산장 순자 할머니란다.", "산장이 바로 저 앞이니 따라오렴. 할 얘기가 있단다.") }),
            Stop(Rest("계곡 산장", "순자 할머니", "sunja", "여기가 계곡 산장이란다. 숨 좀 돌리렴.", "그런데 말이다, 내가 이 산 맨발 등반 기록 보유자거든.", "젊은 사람이 나보다 빠르면 내 체면이 뭐가 되겠니?", "산장 뒤 바위에서 누가 빠른지 내기하자꾸나. 이기면 내 꽃무늬 햇빛가리개를 주마!"),
                Bet(Race(2, 0, "순자 할머니", "sunja"), "visor", "꽃무늬 햇빛가리개"),
                L("아이고, 졌다 졌어! 약속대로 햇빛가리개는 네 거란다.", "머리에 쓰니 영락없는 우리 동네 사람이구나. 푹 쉬렴, 기운이 가득 찬단다.", "이긴 사람한테는 지름길을 알려 주마. 산장 뒤로 곧장 가면 큰 바위벽이 나온단다."),
                L("호호호, 아직 맨발 기록은 내 거란다!", "그래도 잘 따라왔으니 푹 쉬렴. 기운이 가득 찬단다.", "진 사람은 통나무 길로 돌아가는 게 이 산 규칙이란다. 조심하렴!"),
                Log(1.1f, "돌아가는 길 · 통나무 건너기")),
            // ---- the first big wall, up to the pine shelter
            Tall(1),
            Stop(Rest("소나무 쉼터", "봉순 이모", "bongsoon", "어머, 그 큰 벽을 올라왔어? 여기는 소나무 쉼터야.", "나는 약초 캐는 봉순 이모. 마침 심심했는데 잘됐다!", "저 통나무를 한 번도 안 빠지고 건너면 네가 이기는 거야.", "이기면 내 약초 바구니를 줄게. 빠지면... 호호, 내가 이기는 거지!"),
                Bet(Log(1.2f, "소나무 쉼터 · 통나무 내기"), "basket", "약초 바구니", true),
                L("세상에, 한 번도 안 빠졌네! 약초 바구니는 네 거야.", "등에 메니까 진짜 심마니 같다, 얘. 쉬었다 가, 기운이 가득 찰 거야.", "이긴 사람은 곧장 올라가는 길로 보내 줄게."),
                L("풍덩 소리 한번 시원하더라!", "옷 말리면서 쉬었다 가. 기운은 가득 채워 줄게.", "진 사람은 개울 돌다리로 돌아가야 해. 발 조심하고!"),
                Stones(1f, "돌아가는 길 · 개울 돌다리")),
            // ---- the second big wall, up to the spring
            Tall(2),
            Stop(Rest("약수터 쉼터", "매점 덕만 씨", "deokman", "어서 오세요, 약수터 매점 덕만입니다!", "손님, 저랑 내기 한 판 하시죠. 요즘 손님이 없어서 심심했거든요.", "개울 돌다리를 한 번도 안 빠지고 건너면 손님 승리!", "이기시면 우리 매점 명물, 약수 바가지를 허리에 채워 드립니다."),
                Bet(Stones(1.2f, "약수터 · 돌다리 내기"), "gourd", "약수 바가지", true),
                L("이야, 발이 안 젖으셨네요! 약수 바가지 받으세요.", "허리에 차니까 영락없는 약수터 단골이십니다. 약수 한 바가지 드시고 쉬세요.", "이기셨으니 밧줄 길로 바로 안내해 드리죠."),
                L("하하, 신발에서 물이 뚝뚝 떨어지네요!", "약수 한 바가지 드시고 쉬세요. 기운은 가득 채워 드립니다.", "지신 분은 통나무 길로 돌아가셔야 합니다. 매점 규칙이에요."),
                Log(1.4f, "돌아가는 길 · 바람 부는 통나무")),
            // ---- the ropes, up to the woodcutter's shelter, where the uncle has been waiting for his rematch
            Fixed(new Place { scene = "ClimbCourse", kind = "ropes" }),
            Stop(Rematch(Rest("밧줄 쉼터", "철봉 아저씨", "uncle", "어이, 젊은 친구! 여기서 또 만나는구먼.", "입구 계단에서는 내가 깜빡 졸아서 진 거야. 단톡방에서 체면이 말이 아니라고.", "나무꾼 양반한테 쉼터를 빌렸어. 저 계단에서 정정당당하게 다시 붙자고!", "이기면 내 보물 1호, 양은 냄비 뚜껑을 주지."), "woodcutter",
                    L("어이, 젊은 친구! 입구 계단에서 나한테 진 친구 아닌가.", "단톡방에 자랑했더니 다들 안 믿더라고. 증거가 한 번 더 필요해.", "저 계단에서 다시 붙자고. 이번에도 내가 이길 테니까!", "혹시라도 자네가 이기면 내 보물 1호, 양은 냄비 뚜껑을 주지.")),
                Bet(Stairs(1.3f, "철봉 아저씨", "uncle", "밧줄 쉼터 · 계단 복수전", "철봉 아저씨: 이번엔 절대 안 존다! 준비, 땅!"), "lid", "양은 냄비 뚜껑"),
                L("허허... 또 졌네. 단톡방은 당분간 조용히 있어야겠구먼.", "약속은 약속이지. 냄비 뚜껑, 엉덩이에 차면 넘어져도 안 아파! 쉬었다 가게.", "이긴 사람은 바람벽으로 곧장 가는 길이 있어."),
                L("으하하! 봤지? 이게 철봉 삼십 년의 힘이야!", "인증 사진 한 장만 찍고... 됐다. 쉬었다 가게, 기운은 가득 찰 거야.", "진 사람은 떠다니는 돌다리로 돌아가는 거 알지?"),
                Stones(1.5f, "돌아가는 길 · 떠다니는 돌다리")),
            // ---- the windy wall, up to the wind shelter
            Tall(3),
            Stop(Rest("바람 쉼터", "김 부장", "manager_kang", "아이고 무릎이야... 나는 김 부장이라고 하네.", "회사 야유회 왔다가 길을 잃었지 뭔가. 심심한데 내기나 하세.", "저 바람 부는 통나무를 한 번도 안 빠지고 건너면 자네가 이기는 걸로.", "이기면 내 결재 도장 목걸이를 주지. 뭐든 승인해 주는 도장이야!"),
                Bet(Log(1.5f, "바람 쉼터 · 바람 통나무 내기"), "stamp", "결재 도장 목걸이", true),
                L("허허, 승인! 자네 균형 감각을 결재하겠네.", "도장 목걸이를 걸어 주지. 이제 자네가 부장이야. 쉬었다 가게.", "이긴 사람은 곧장 올라가는 길로 보내 주지."),
                L("반려! 물에 빠진 보고서는 받을 수 없네.", "그래도 쉬었다 가게. 기운은 가득 찰 걸세.", "진 사람은 돌다리 길로 돌아가게. 회사 규정일세."),
                Stones(1.6f, "돌아가는 길 · 구름 돌다리")),
            // ---- the hard wall in the wind, up to the cloud shelter, where Sunja wants her record back
            Tall(4),
            Stop(Rematch(Rest("구름 쉼터", "순자 할머니", "sunja", "아이고, 여기서 또 보는구나! 선녀 언니 쉼터에 놀러 왔단다.", "산장에서는 내가 맨발이라 미끄러진 거란다.", "이번엔 바람 부는 바위에서 다시 붙자꾸나. 맨발 기록을 되찾아야겠다!", "이기면 선녀 언니한테 빌린 날개옷을 주마."), "fairy",
                    L("호호호, 산장에서 나한테 진 젊은이 아니니!", "여기는 구름 쉼터란다. 선녀 언니가 자리를 비워서 내가 지키고 있지.", "심심한데 바람 부는 바위에서 한 번 더 붙자꾸나.", "이번에 이기면 선녀 언니한테 빌린 날개옷을 주마.")),
                Bet(Race(5, 0, "순자 할머니", "sunja"), "wings", "선녀 날개옷"),
                L("아이고 허리야... 이제 맨발 기록은 네 거란다.", "날개옷을 입혀 주마. 날지는 못해도 바람에는 잘 펄럭인단다. 푹 쉬렴.", "이긴 사람은 정상 쪽 벽으로 바로 가는 길이 있단다."),
                L("호호호, 맨발 육십 년은 아무도 못 이긴단다!", "그래도 여기까지 온 게 어디니. 푹 쉬렴, 기운이 가득 찬단다.", "진 사람은 구름 위 통나무 길로 돌아가야 한단다."),
                Log(1.6f, "돌아가는 길 · 구름 위 통나무")),
            // ---- the wall that leans out, up to the goblin's hut under the summit
            Tall(5),
            Stop(Rest("정상 밑 대피소", "도깨비", "goblin", "으하하! 사람이 여기까지 올라오다니!", "여기는 정상 밑 대피소다. 나는 내기라면 사족을 못 쓰는 도깨비지.", "저 돌계단 끝까지 나보다 먼저 가면 네가 이기는 거다.", "이기면 내 뿔 한 쌍을 머리에 붙여 주마!"),
                Bet(Stairs(1.5f, "도깨비", "goblin", "대피소 · 도깨비 돌계단 내기", "도깨비: 으하하! 도깨비 다리가 얼마나 빠른지 보여 주마!"), "horns", "도깨비 뿔"),
                L("으아악, 사람한테 지다니! 도깨비 망신이다!", "약속대로 뿔을 붙여 주마. 제법 어울리는구나. 쉬어 가거라.", "이제 남은 건 정상 벽 하나뿐이다. 곧장 가거라!"),
                L("으하하! 도깨비를 이기려면 백 년은 이르다!", "그래도 쉬어 가거라. 기운은 가득 채워 주마.", "진 놈은 떠다니는 돌다리를 건너서 돌아가거라!"),
                Stones(1.7f, "돌아가는 길 · 도깨비 돌다리")),
            // ---- the summit wall
            new Place { scene = Name("Tall6"), tall = 6, summit = true, npc = "산신령", npcBody = "mountain_spirit",
                lines = L("허허허, 맨손으로 여기까지 올랐구나.", "계단도, 다리도, 바람도, 튀어나온 바위도 다 이겨 냈으니 장하다.", "산에서 만난 이들이 모두 축하하러 왔느니라.", "자, 정상 사진 한 장 찍자꾸나. 김치!") });

        /// <summary>The wall of a place (a big one, or a low one for a race).</summary>
        public static ClimbSim.WallSpec Spec(Place p) => p.tall > 0 ? ClimbSim.WallSpec.Tall(p.tall) : ClimbSim.WallSpec.Stage(p.stage, p.variant);

        /// <summary>Hearts left on the way; 0 = start the next place with full hearts.</summary>
        public static int hearts;
        /// <summary>Seconds of play since the bridge.</summary>
        public static float time;
        /// <summary>The way walks itself (talks go on, flags lead to the next place): for the automatic test and for demos.</summary>
        public static bool auto;
        /// <summary>Where the hero is on the way (a shelter's scene is visited twice, so the scene's name is not enough). -1 = look it up by the scene.</summary>
        static int at = -1;
        /// <summary>Bets played so far: the bet's scene, and whether the hero won.</summary>
        static readonly Dictionary<string, bool> results = new Dictionary<string, bool>();
        /// <summary>Bets whose way round is let off: the hero ran out of hearts on it once.</summary>
        static readonly HashSet<string> letOff = new HashSet<string>();
        /// <summary>What the hero has won and wears, in the order it was won.</summary>
        public static readonly List<string> items = new List<string>();
        /// <summary>The hero is coming back to a shelter out of hearts.</summary>
        public static bool fainted;

        public static int IndexOf(string scene) { for (int i = 0; i < Places.Length; i++) if (Places[i].scene == scene) return i; return -1; }
        public static int At { get { string s = SceneManager.GetActiveScene().name; return at >= 0 && at < Places.Length && Places[at].scene == s ? at : IndexOf(s); } }
        public static Place Here { get { int i = At; return i >= 0 ? Places[i] : null; } }
        public static bool OnTheWay => At >= 0;
        public static bool HasNext { get { int i = At; return i >= 0 && i + 1 < Places.Length; } }
        public static bool AtSummit { get { var h = Here; return h != null && h.summit; } }
        static void Go(int i) { at = i; SceneManager.LoadScene(Places[i].scene); }
        /// <summary>The bet before place i (its scene), or null.</summary>
        static string BetBefore(int i) { for (int j = i - 1; j >= 0; j--) if (Places[j].bet) return Places[j].scene; return null; }
        public static bool Won(string betScene) => betScene != null && results.TryGetValue(betScene, out bool w) && w;
        public static bool Played(string betScene) => betScene != null && results.ContainsKey(betScene);
        /// <summary>On to the next place. The way round after a bet is only for the one who lost it.</summary>
        public static void Next()
        {
            int i = At; if (i < 0) return;
            i++;
            while (i < Places.Length - 1 && Places[i].detour) { string b = BetBefore(i); if (Played(b) && !Won(b) && !letOff.Contains(b)) break; i++; }
            if (i < Places.Length) Go(i);
        }
        public static void Restart() { hearts = 0; time = 0; results.Clear(); letOff.Clear(); items.Clear(); fainted = false; Go(0); }
        /// <summary>A bet is over. The winner wears the prize from now on.</summary>
        public static void Result(bool won)
        {
            var h = Here; if (h == null || !h.bet) return;
            results[h.scene] = won;
            if (won && h.item != null && !items.Contains(h.item)) items.Add(h.item);
            HeroOutfit.RefreshAll();
        }
        /// <summary>Where the climb starts again from this place: the last shelter before it (this place itself when there is none yet).</summary>
        public static int ShelterBefore(int i) { for (int j = i - 1; j >= 0; j--) if (Places[j].kind == "shelter") return j; return -1; }
        /// <summary>Out of hearts. True = another place is being loaded.</summary>
        public static bool BackToShelter()
        {
            hearts = 0;
            int i = At, j = i < 0 ? -1 : ShelterBefore(i);
            if (j < 0) return false;
            fainted = Places[j].after;
            if (fainted && Places[i].detour) letOff.Add(BetBefore(i));      // the way round was too much: next time straight on
            Go(j); return true;
        }
        /// <summary>What the one at this shelter says now: the proposal, a rematch, the talk after the bet, or a word for someone carried in out of hearts.</summary>
        public static string[] ShelterLines(Place h)
        {
            if (h.after)
            {
                if (fainted) { fainted = false; return new[] { "아이고, 기운이 다 빠져서 왔구나!", "여기서 푹 쉬었다 가. 기운이 다시 가득 찰 거야.", "길이 험하면 무리하지 말고 천천히 가렴." }; }
                return Won(BetBefore(At)) ? h.win : h.lose;
            }
            fainted = false;
            return h.linesIfLost != null && Played(h.rematchOf) && !Won(h.rematchOf) ? h.linesIfLost : h.lines;
        }
        /// <summary>The mountain spirit has a word about what the hero is wearing.</summary>
        public static string[] SummitLines(Place h)
        {
            var list = new List<string>(h.lines);
            int total = 0; foreach (var p in Places) if (p.bet && p.item != null) total++;
            string wear = items.Count == 0 ? "그런데 내기는 하나도 못 이겼구나. 빈손이어도 정상은 정상이니라."
                : items.Count >= total ? $"허허, 내기를 {total}번 다 이겨서 온몸이 전리품이로구나! 이 산의 내기왕이니라."
                : $"그런데 그 차림은 뭐냐... 내기에서 딴 물건을 {items.Count}개나 걸쳤구나. 허허허!";
            list.Insert(Mathf.Min(2, list.Count), wear);
            return list.ToArray();
        }
        public static string Clock(float t) => Mathf.FloorToInt(t / 60) + ":" + Mathf.FloorToInt(t % 60).ToString("00");
    }
}
