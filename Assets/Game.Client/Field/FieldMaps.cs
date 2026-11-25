using System.Collections.Generic;
using UnityEngine;

namespace Game.Client.Field
{
    // The walkable maps, one per story chapter that has one. A chapter without a map is played
    // from the node map.
    public static class FieldMaps
    {
        private static readonly Color RoninGrey = new Color(0.52f, 0.5f, 0.47f);
        private static readonly Color OwnerOchre = new Color(0.72f, 0.6f, 0.4f);
        private static readonly Color BeggarBrown = new Color(0.5f, 0.44f, 0.36f);
        private static readonly Color GangDark = new Color(0.3f, 0.31f, 0.34f);
        private static readonly Color BossSlate = new Color(0.4f, 0.36f, 0.34f);
        private static readonly Color BlackCloth = new Color(0.2f, 0.2f, 0.22f);
        private static readonly Color PhysicianGrey = new Color(0.64f, 0.66f, 0.64f);
        private static readonly Color RivalBlack = new Color(0.27f, 0.27f, 0.3f);
        private static readonly Color IronMask = new Color(0.42f, 0.43f, 0.46f);
        private static readonly Color CadetBlack = new Color(0.24f, 0.25f, 0.28f);
        private static readonly Color PlumWhite = new Color(0.86f, 0.85f, 0.82f);
        private static readonly Color MasterWhite = new Color(0.93f, 0.92f, 0.9f);
        private static readonly Color GirlPale = new Color(0.78f, 0.74f, 0.7f);

        public static IReadOnlyList<FieldMap> All { get; } = new[] { Chapter1(), Chapter2(), Chapter3() };

        // The map of a chapter, by its label ("1장"); null if it has none.
        public static FieldMap ForChapter(string chapterLabel)
        {
            foreach (FieldMap map in All)
            {
                if (map.ChapterLabel == chapterLabel)
                    return map;
            }
            return null;
        }

        // 1장, 한수 나루. The riverbank beside the bridge is the hub: the market street lies south
        // of it, the lane behind the inn at the street's west end, and the bridge at the north end,
        // where its height hides nothing.
        //
        //            north: river, far bank
        //        ┌──┐
        //        │D │ bridge deck (1-7, 1-6)
        //        │  │~~~~~~~~~~~ river ~~~~~~~~~~
        //   yard │ramp┌──────────────┐
        //  ┌──C──┤base│ A riverbank  │  1-1, 1-4, 1-5, start
        //  │lane │    └──┬────┬──────┘
        //  │     │inn 포자│conn│
        //  ├─────┴───────┴────┤
        //  │   B market street │  1-2
        //  └───────────────────┘
        public static FieldMap Chapter1()
        {
            var map = new FieldMap
            {
                ChapterLabel = "1장",
                PlaceName = "한수 나루",
                Start = new Vector2(10.3f, 11.6f),
                WaterFromZ = 19.9f,
                Look = new FieldLook
                {
                    SkyTop = new Color(0.60f, 0.66f, 0.71f),
                    SkyHorizon = new Color(0.86f, 0.87f, 0.84f),
                    Fog = new Color(0.80f, 0.82f, 0.81f),
                    FogStart = 26f,
                    FogEnd = 120f,
                },
            };

            map.Zones = new[]
            {
                new FieldZone("A", "강둑", 0,
                    new FieldRect(3.5f, 14f, 9.5f, 19.5f, FieldGround.Sand)),
                new FieldZone("B", "나루 저잣길", 1,
                    new FieldRect(-9.5f, 8.5f, 0f, 5.5f, FieldGround.Paving),
                    new FieldRect(3.5f, 8.5f, 5.5f, 9.5f, FieldGround.Earth)),
                new FieldZone("C", "객점 뒷골목", 2,
                    new FieldRect(-14f, -9.5f, 0f, 13.5f, FieldGround.Earth),
                    new FieldRect(-9.5f, -5.5f, 10.5f, 13.5f, FieldGround.Earth)),
                new FieldZone("D", "다리 위", 5,
                    new FieldRect(-2.2f, 3.5f, 13.2f, 15.5f, FieldGround.Paving),
                    new FieldRect(-2.2f, 2.2f, 15.5f, 21f, FieldGround.Paving, 0f, BridgeHeight),
                    new FieldRect(-2.2f, 2.2f, 21f, 29.5f, FieldGround.Planks, BridgeHeight, BridgeHeight)),
            };

            map.Gates = new[]
            {
                new FieldGate(1, 3.5f, 9.5f, 8.5f, 9.5f),
                new FieldGate(2, -9.5f, 0f, -9.5f, 5.5f),
                new FieldGate(5, 3.5f, 13.2f, 3.5f, 15.5f),
            };

            map.Targets = new[]
            {
                // 1-1 눈을 뜨다: 낭인, on the bank beside the bridge.
                new FieldTarget(1, 6.4f, 17.4f, FieldActorModel.Ronin, RoninGrey),
                // 1-2 먹을 것을 찾아서: 왕가 주인 in front of 왕가포자; it ends at the woodpile behind the inn.
                new FieldTarget(2, 0.2f, 4.2f, FieldActorModel.Ronin, OwnerOchre).MovesTo(-11f, 9.9f),
                // 1-3 한 조각의 떡, 낯선 시선: 노팔 by the woodpile.
                new FieldTarget(3, -12.3f, 11.2f, FieldActorModel.Ronin, BeggarBrown, 0.96f),
                // 1-4 동냥 수련: 흑사방 졸개 at the foot of the bridge.
                new FieldTarget(4, 5.3f, 13.7f, FieldActorModel.Ronin, GangDark),
                // 1-5 몽둥이와 삼재: 노팔 by the water.
                new FieldTarget(5, 11.2f, 16.8f, FieldActorModel.Ronin, BeggarBrown, 0.96f),
                // 1-6 다리의 주인: 마충 on the bridge.
                new FieldTarget(6, 0f, 23.6f, FieldActorModel.Ronin, BossSlate, 1.12f),
                // 1-7 데려가는 자들: 흑의인, farther along the bridge. The script sets it at night.
                new FieldTarget(7, 0.3f, 27.4f, FieldActorModel.BlackSwordsman, BlackCloth).WithMood("밤"),
            };

            map.Buildings = new[]
            {
                // 객점: two storeys; the yard behind it (north) is the one place a building hides the way.
                new FieldBuilding(FieldBuildingKind.Inn, -6.5f, 8f, 6f, 5f, 4.4f, 1.5f, FieldSide.South, 1),
                new FieldBuilding(FieldBuildingKind.BunShop, -0.4f, 7.4f, 5.4f, 2.8f, 2.3f, 0.9f, FieldSide.South, 2),
                // West of the lane.
                new FieldBuilding(FieldBuildingKind.House, -16.6f, 2.4f, 4.6f, 4.4f, 2.8f, 1.3f, FieldSide.East, 3),
                new FieldBuilding(FieldBuildingKind.House, -16.8f, 7.6f, 5f, 4.6f, 3f, 1.4f, FieldSide.East, 4),
                new FieldBuilding(FieldBuildingKind.House, -16.5f, 12.6f, 4.4f, 4.2f, 2.7f, 1.2f, FieldSide.East, 5),
                // North of the lane and the yard.
                new FieldBuilding(FieldBuildingKind.House, -11.5f, 16.6f, 6f, 4.4f, 3f, 1.4f, FieldSide.South, 6),
                new FieldBuilding(FieldBuildingKind.Shed, -6.6f, 15.5f, 3f, 2.6f, 2.1f, 0.8f, FieldSide.South, 7),
                // East of the bank.
                new FieldBuilding(FieldBuildingKind.House, 17f, 11.5f, 4.6f, 5f, 2.9f, 1.3f, FieldSide.West, 8),
                new FieldBuilding(FieldBuildingKind.Shed, 17.2f, 17f, 4.4f, 4f, 2.4f, 1f, FieldSide.West, 9),
            };

            var p = new List<FieldProp>();
            void Add(FieldPropKind kind, float x, float z, float yaw = 0f, float size = 1f, int tone = 0)
                => p.Add(new FieldProp(kind, x, z, yaw, size, tone));

            // --- B: the market street ---
            Add(FieldPropKind.LowWall, -0.5f, -0.35f, 0f, 18f);
            Add(FieldPropKind.LowWall, 8.95f, 2.6f, 90f, 5.8f);
            Add(FieldPropKind.Stall, -8.2f, 4.8f, 180f, 1f, 0);
            Add(FieldPropKind.Stall, -4.9f, 4.8f, 180f, 1f, 1);
            Add(FieldPropKind.Person, -7.6f, 3.7f, 10f, 1f, 1);
            Add(FieldPropKind.Person, -4.6f, 3.7f, -15f, 0.95f, 2);
            Add(FieldPropKind.LanternPost, -3.3f, 5.15f);
            Add(FieldPropKind.SignPost, -9f, 5.1f);
            // 왕가포자's front: the steamers, a table and a bench.
            Add(FieldPropKind.Steamer, 1.7f, 5f);
            Add(FieldPropKind.Steamer, 2.75f, 5.05f, 0f, 0.8f);
            Add(FieldPropKind.Table, -2.2f, 4.95f);
            Add(FieldPropKind.Bench, -2.2f, 4.15f);
            Add(FieldPropKind.Well, 5.9f, 2.6f);
            Add(FieldPropKind.Person, 7.2f, 1.7f, -60f, 1f, 3);
            Add(FieldPropKind.Cart, -2f, 0.95f, 80f);
            Add(FieldPropKind.CrateStack, 2.4f, 0.6f, 0f);
            Add(FieldPropKind.Barrel, 3.5f, 0.55f);
            Add(FieldPropKind.Person, 1f, 1.5f, 200f, 1f, 4);
            Add(FieldPropKind.Jar, -7.2f, 0.5f);
            Add(FieldPropKind.Jar, -7.95f, 0.6f, 0f, 0.85f);
            Add(FieldPropKind.Sacks, -5.6f, 0.75f);
            Add(FieldPropKind.Basket, -8.9f, 0.5f);
            Add(FieldPropKind.Person, 6.6f, 4.7f, 150f, 1.02f, 0);
            Add(FieldPropKind.LanternPost, 8.05f, 5.1f);
            Add(FieldPropKind.Puddle, -1f, 2.9f, 30f, 1.2f);
            Add(FieldPropKind.Puddle, 4.2f, 4.2f, 80f, 0.8f);
            Add(FieldPropKind.Tree, 10.4f, 1.2f, 0f, 0.9f);
            Add(FieldPropKind.Bush, 9.9f, 4.6f);
            Add(FieldPropKind.Jar, 3.6f, 5.15f, 0f, 0.8f);
            Add(FieldPropKind.Basket, -4.25f, 0.5f, 0f, 1f, 1);
            Add(FieldPropKind.Bench, 3.6f, -1.1f, 10f);
            Add(FieldPropKind.Crate, 8f, 0.55f, 20f, 0.9f);
            Add(FieldPropKind.Barrel, 7.1f, 0.5f, 0f, 0.95f);
            Add(FieldPropKind.Sacks, 0.4f, -1.2f);
            Add(FieldPropKind.Cart, 5.2f, -1.6f, 100f);
            Add(FieldPropKind.Bush, -6.5f, -1.3f);
            Add(FieldPropKind.Rock, -3.4f, -1.5f);
            // --- the way up from the street to the bank ---
            Add(FieldPropKind.Crate, 4.05f, 6.3f, 12f);
            Add(FieldPropKind.Jar, 2.95f, 6.5f);
            Add(FieldPropKind.Bush, 2.9f, 8.3f);
            Add(FieldPropKind.Person, 7.8f, 8.3f, 215f, 0.97f, 2);
            Add(FieldPropKind.NetRack, 9.5f, 7.4f, 90f);
            Add(FieldPropKind.Boat, 11.6f, 7.1f, 75f);
            Add(FieldPropKind.Fence, 11.25f, 9.15f, 0f, 5.3f);
            // --- A: the riverbank ---
            Add(FieldPropKind.StrawMat, 9.8f, 11.1f, 20f);
            Add(FieldPropKind.Sacks, 13.2f, 10.25f);
            Add(FieldPropKind.Boat, 13f, 12.6f, 15f);
            Add(FieldPropKind.Crate, 4.3f, 18.75f, 8f);
            Add(FieldPropKind.Barrel, 4.2f, 17.7f);
            Add(FieldPropKind.LanternPost, 3.95f, 16.1f);
            Add(FieldPropKind.Rock, 7.9f, 19f);
            Add(FieldPropKind.NetRack, 9f, 18.9f);
            Add(FieldPropKind.Person, 8.4f, 17.7f, 20f, 1f, 3);
            Add(FieldPropKind.Bollard, 10.6f, 19.15f);
            Add(FieldPropKind.Bollard, 12.4f, 19.15f);
            Add(FieldPropKind.Basket, 13.3f, 18.4f);
            Add(FieldPropKind.Willow, 15.1f, 19.3f);
            // 나루: the landing stage and the boats moored at it.
            Add(FieldPropKind.Pier, 11.5f, 19.4f, 0f, 5.6f);
            Add(FieldPropKind.Boat, 9.7f, 22.6f, 12f);
            Add(FieldPropKind.Boat, 13.3f, 22.9f, -8f);
            Add(FieldPropKind.Boat, 6.6f, 26.5f, 78f);
            Add(FieldPropKind.Boat, 17.5f, 25f, 100f);
            Add(FieldPropKind.Tree, 16.8f, 6.4f, 0f, 0.8f);
            Add(FieldPropKind.Campfire, 11.3f, 10.6f);
            Add(FieldPropKind.Jar, 12.2f, 10.2f, 0f, 0.8f);
            Add(FieldPropKind.DryingRack, 11.8f, 18.55f);
            Add(FieldPropKind.Basket, 10.45f, 18.4f, 0f, 1f, 1);
            Add(FieldPropKind.Crate, 5.1f, 18.9f, -6f, 0.85f);
            Add(FieldPropKind.Sacks, 13.35f, 17.5f);
            Add(FieldPropKind.Rock, 6.4f, 19.15f, 40f, 0.8f);
            Add(FieldPropKind.Rock, 13.5f, 19.2f, 110f, 0.7f);
            Add(FieldPropKind.Reeds, 5.6f, 20f);
            Add(FieldPropKind.Reeds, 7.2f, 20.15f);
            Add(FieldPropKind.Reeds, 8.9f, 20.05f);
            Add(FieldPropKind.Reeds, 14.4f, 20f);
            Add(FieldPropKind.Reeds, 16.2f, 20.2f);
            Add(FieldPropKind.Reeds, 18.4f, 20.1f);
            Add(FieldPropKind.Reeds, -5f, 20.1f);
            Add(FieldPropKind.Reeds, -7.4f, 20.2f);
            Add(FieldPropKind.Reeds, -10.2f, 20.05f);
            Add(FieldPropKind.Boat, -8f, 22.6f, 95f);
            Add(FieldPropKind.Barrel, 13.5f, 16.6f, 0f, 0.9f);
            // --- between the shops and the bridge (not walked) ---
            Add(FieldPropKind.Bush, -3.5f, 11f);
            Add(FieldPropKind.Bush, -1f, 10.6f, 0f, 0.8f);
            Add(FieldPropKind.Jar, 1f, 10.2f);
            Add(FieldPropKind.Rock, 2.4f, 11.3f);
            Add(FieldPropKind.LowWall, -1f, 12.8f, 0f, 9f);
            // --- west of the bridge ---
            Add(FieldPropKind.Willow, -3.9f, 18.5f);
            Add(FieldPropKind.Rock, -3.3f, 16.2f);
            Add(FieldPropKind.Bush, -4.2f, 14f);
            // --- D: the bridge's far end is shut off by the toll-takers' barricade ---
            Add(FieldPropKind.Fence, 0f, 29.85f, 0f, 4.4f);
            Add(FieldPropKind.CrateStack, -1.1f, 30.6f, 10f);
            Add(FieldPropKind.Barrel, 1.2f, 30.5f);
            // --- C: the lane behind the inn ---
            Add(FieldPropKind.Woodpile, -12.2f, 12.95f);
            Add(FieldPropKind.ChoppingBlock, -13.4f, 11.6f);
            Add(FieldPropKind.Barrel, -13.5f, 6.2f);
            Add(FieldPropKind.Barrel, -13.45f, 5.35f, 0f, 0.9f);
            Add(FieldPropKind.Crate, -10f, 7.6f, 5f);
            Add(FieldPropKind.Jar, -10f, 8.6f);
            Add(FieldPropKind.Sacks, -13.3f, 1f);
            Add(FieldPropKind.Crate, -13.45f, 8.9f, 10f, 0.9f);
            Add(FieldPropKind.Basket, -10.05f, 2.4f);
            Add(FieldPropKind.Jar, -13.5f, 3.2f, 0f, 0.9f);
            Add(FieldPropKind.Bush, -9.2f, 14.6f, 0f, 0.8f);
            Add(FieldPropKind.Puddle, -11.6f, 4.4f, 60f);
            Add(FieldPropKind.Basket, -8.8f, 10.95f);
            Add(FieldPropKind.Laundry, -7.5f, 13.1f);
            Add(FieldPropKind.Jar, -6f, 10.95f);
            Add(FieldPropKind.Jar, -6.05f, 11.75f, 0f, 0.85f);
            Add(FieldPropKind.LowWall, -7.5f, 13.85f, 0f, 4f);
            Add(FieldPropKind.LowWall, -5.15f, 12.2f, 90f, 3.4f);
            Add(FieldPropKind.Tree, -15.4f, 16.9f);
            Add(FieldPropKind.LowWall, -11.75f, -0.35f, 0f, 4.5f);
            map.Props = p.ToArray();
            return map;
        }

        // 2장, 야곡. A valley between cliffs where no sun reaches the floor. From the mouth in the
        // south: the kneeling rows of the mouth (2-1), the barracks yard (2-3, and the jail's door
        // in the west cliff), the training yard at the head (2-2, 2-5, 2-6, 2-7) under the
        // instructor's hall. The jail (2-4) is a room in the rock, kept apart from the valley
        // floor so nothing walks over anything: its door in the cliff takes one there.
        //
        //                 hall
        //   ┌──────────────────────┐
        //   │ C 연무장   plaques 단 │ 2-5, 2-7, 2-2, 2-6
        //   │       ┌──────────────┘
        //   │ B 숙소 │ barracks        2-3; jail door (west cliff)
        //   └─┐   ┌─┘
        //     │ A │ 어귀               2-1, start
        //     └───┘
        //   (south, apart)  D 뇌옥     2-4
        public static FieldMap Chapter2()
        {
            var map = new FieldMap
            {
                ChapterLabel = "2장",
                PlaceName = "야곡",
                Setting = FieldSetting.Valley,
                Start = new Vector2(0f, 1.2f),
                Look = new FieldLook
                {
                    SkyTop = new Color(0.5f, 0.55f, 0.6f),
                    SkyHorizon = new Color(0.76f, 0.78f, 0.78f),
                    Fog = new Color(0.66f, 0.69f, 0.7f),
                    FogStart = 22f,
                    FogEnd = 100f,
                },
                // Straight faces: a shoulder narrowing the mouth would stand between the camera and
                // anyone by the jail's door.
                WestCliff = new[] { new Vector2(-12f, -9f), new Vector2(-12f, 52f) },
                EastCliff = new[] { new Vector2(12f, -9f), new Vector2(12f, 52f) },
                Cutaway = Rect.MinMaxRect(-14f, -44f, 14f, -27f),
            };

            map.Zones = new[]
            {
                new FieldZone("A", "골짜기 어귀", 0,
                    new FieldRect(-7.5f, 7.5f, 0f, 11f, FieldGround.Earth)),
                new FieldZone("B", "숙소 마당", 1,
                    new FieldRect(-11f, 6.5f, 11f, 23f, FieldGround.Earth)),
                new FieldZone("C", "연무장", 1,
                    new FieldRect(-11f, 6.5f, 23f, 28f, FieldGround.Paving),
                    new FieldRect(-11f, 11f, 28f, 42f, FieldGround.Paving)),
                new FieldZone("D", "지하 뇌옥", 3,
                    new FieldRect(-8f, 8f, -40f, -37.4f, FieldGround.Paving)),
            };

            map.Gates = new[]
            {
                new FieldGate(1, -7.5f, 11f, 7.5f, 11f),
                // The jail's barred door in the west cliff.
                new FieldGate(3, -11f, 14.9f, -11f, 16.7f),
            };

            map.Portals = new[]
            {
                new FieldPortal("뇌옥", 3,
                    new Vector2(-10.6f, 15.8f), new Vector2(-8.7f, 15.8f), 90f,
                    new Vector2(-7.5f, -38.7f), new Vector2(-5.6f, -38.7f), 90f),
            };

            map.Targets = new[]
            {
                // 2-1 번호가 붙다: 묵야, at the end of the two kneeling rows.
                new FieldTarget(1, 0f, 9.4f, FieldActorModel.Ronin, PhysicianGrey),
                // 2-2 꼴찌: 칠호 in the yard, at night by the script.
                new FieldTarget(2, -2.5f, 31f, FieldActorModel.BlackSwordsman, RivalBlack).WithMood("밤"),
                // 2-3 지급복과 청록 천: the iron-masked instructor at the barracks.
                new FieldTarget(3, 4.8f, 16.5f, FieldActorModel.BlackSwordsman, IronMask, 1.08f),
                // 2-4 지하 뇌옥: 노팔 behind his cell's bars; the mark is on the corridor side. The stage
                // leaves the protagonist in the corridor, by the bars.
                new FieldTarget(4, 3f, -38.3f, FieldActorModel.Ronin, BeggarBrown, 0.96f).Behind(0f, 1.7f).MovesTo(1.4f, -38.6f),
                // 2-5 번호로 불리는 아이들: 십이호 under the board of thirteen plaques.
                new FieldTarget(5, -7.2f, 39.4f, FieldActorModel.BlackSwordsman, CadetBlack),
                // 2-6 졸업 비무: 칠호, in snow by the script.
                new FieldTarget(6, 3.2f, 33.2f, FieldActorModel.BlackSwordsman, RivalBlack).WithMood("눈"),
                // 2-7 버릴 패: the instructor before his platform, in snow.
                new FieldTarget(7, 0f, 37.6f, FieldActorModel.BlackSwordsman, IronMask, 1.12f).WithMood("눈"),
            };

            map.Buildings = new[]
            {
                // The barracks along the east cliff, its doors on the yard.
                new FieldBuilding(FieldBuildingKind.Barracks, 9.5f, 16f, 4f, 9f, 2.4f, 1.1f, FieldSide.West, 21),
                // The instructor's hall at the head of the yard: north of everything.
                new FieldBuilding(FieldBuildingKind.Hall, 0f, 46.6f, 10f, 5f, 3.2f, 1.7f, FieldSide.South, 22),
            };

            var p = new List<FieldProp>();
            void Add(FieldPropKind kind, float x, float z, float yaw = 0f, float size = 1f, int tone = 0)
                => p.Add(new FieldProp(kind, x, z, yaw, size, tone));

            // --- A: the mouth. Two rows of black-clad men kneeling, facing the aisle. ---
            for (int i = 0; i < 4; i++)
            {
                float z = 3.6f + i * 1.4f;
                Add(FieldPropKind.Kneeler, -2.4f, z, 90f, 1f, i);
                Add(FieldPropKind.Kneeler, 2.4f, z, 270f, 1f, i + 2);
            }
            Add(FieldPropKind.Brazier, -5.6f, 2.2f);
            Add(FieldPropKind.Brazier, 5.6f, 2.2f);
            Add(FieldPropKind.Rock, -6.9f, 5.2f, 30f, 1.1f);
            Add(FieldPropKind.Rock, 6.8f, 7.6f, 200f, 1.2f);
            Add(FieldPropKind.Rock, -6.8f, 9.6f, 120f, 0.8f);
            Add(FieldPropKind.Rock, 6.9f, 3.4f, 80f, 0.7f);
            Add(FieldPropKind.SignPost, 5.2f, 0.6f);
            Add(FieldPropKind.Bush, -6.6f, 0.8f, 0f, 0.8f);
            // The mouth is narrower than the valley: rock and brush either side of it.
            Add(FieldPropKind.Rock, -9.6f, 2.4f, 10f, 1.4f);
            Add(FieldPropKind.Rock, 9.8f, 5.6f, 150f, 1.5f);
            Add(FieldPropKind.Bush, -9.4f, 7.2f, 0f, 1.1f);
            Add(FieldPropKind.Bush, 9.2f, 1.4f, 0f, 1f);
            Add(FieldPropKind.Rock, -10.4f, 9.6f, 70f, 1.2f);
            Add(FieldPropKind.Bush, 10.1f, 9.4f, 0f, 0.9f);
            Add(FieldPropKind.Puddle, 1.6f, 1.8f, 40f, 0.8f);
            Add(FieldPropKind.Basket, -5.2f, 9.9f);

            // --- B: the barracks yard; the jail's door in the west cliff between two braziers. ---
            Add(FieldPropKind.JailDoor, -11.4f, 15.8f, 90f);
            Add(FieldPropKind.Brazier, -10.1f, 13.5f);
            Add(FieldPropKind.Brazier, -10.1f, 18.1f);
            Add(FieldPropKind.Well, -3.4f, 19f);
            Add(FieldPropKind.Bucket, -2f, 17.6f);
            Add(FieldPropKind.Laundry, -0.8f, 22.2f, 0f, 1f, 4);
            Add(FieldPropKind.Laundry, 3.6f, 22.2f, 0f, 1f, 1);
            Add(FieldPropKind.Bench, 2.2f, 12.8f);
            Add(FieldPropKind.Barrel, 6.0f, 12.0f);
            Add(FieldPropKind.Barrel, 6.05f, 20.6f, 0f, 0.9f);
            Add(FieldPropKind.Jar, 5.95f, 21.5f, 0f, 0.85f);
            Add(FieldPropKind.Crate, -10.2f, 21.9f, 8f);
            Add(FieldPropKind.Sacks, -8.6f, 22.1f);
            Add(FieldPropKind.Woodpile, -6.2f, 12.1f);
            Add(FieldPropKind.ChoppingBlock, -4.2f, 12.5f);
            // Between the barracks and the yard, not walked.
            Add(FieldPropKind.Woodpile, 9.4f, 23.4f, 0f, 0.9f);
            Add(FieldPropKind.CrateStack, 8.2f, 25.8f, 10f);
            Add(FieldPropKind.Barrel, 10.6f, 26.2f);
            Add(FieldPropKind.Rock, 10.8f, 21.2f, 0f, 0.8f);

            // --- C: the training yard. ---
            Add(FieldPropKind.PlaqueBoard, -7.2f, 41.4f, 0f, 4.2f);
            Add(FieldPropKind.Platform, 0f, 40.2f);
            Add(FieldPropKind.Brazier, -3.6f, 40.5f);
            Add(FieldPropKind.Brazier, 3.6f, 40.5f);
            Add(FieldPropKind.Brazier, -10.2f, 28.8f);
            Add(FieldPropKind.Brazier, 10.3f, 41.1f);
            Add(FieldPropKind.WeaponRack, 10.4f, 31.2f, 270f);
            Add(FieldPropKind.WeaponRack, 10.4f, 35.4f, 270f);
            Add(FieldPropKind.WeaponRack, -10.4f, 33.4f, 90f);
            Add(FieldPropKind.Dummy, 7.4f, 29.6f);
            Add(FieldPropKind.Dummy, 8.2f, 38.2f, 20f);
            Add(FieldPropKind.Dummy, -6.6f, 35.2f, -15f);
            Add(FieldPropKind.Bench, -4.4f, 24.2f);
            Add(FieldPropKind.Barrel, 5.95f, 24.1f, 0f, 0.9f);
            Add(FieldPropKind.Bucket, 5.3f, 24.6f);

            // --- D: the jail. A corridor along a row of barred cells; steps up at the west end. ---
            Add(FieldPropKind.Stairs, -7.3f, -38.7f, 270f);
            Add(FieldPropKind.Bars, 0.8f, -37.2f, 0f, 14.4f);
            Add(FieldPropKind.CellWall, -2.4f, -35.6f, 90f, 3f);
            Add(FieldPropKind.CellWall, 1.0f, -35.6f, 90f, 3f);
            Add(FieldPropKind.CellWall, 5.0f, -35.6f, 90f, 3f);
            Add(FieldPropKind.StrawBed, 3.6f, -35.2f, 90f);
            Add(FieldPropKind.StrawBed, -0.6f, -35.1f, 90f);
            Add(FieldPropKind.Bucket, -1.6f, -36.4f, 0f, 0.9f);
            Add(FieldPropKind.Bucket, 4.4f, -36.5f, 0f, 0.9f);
            Add(FieldPropKind.Brazier, 7.4f, -39.4f);
            Add(FieldPropKind.Puddle, -2.8f, -39.2f, 20f, 0.6f);
            Add(FieldPropKind.Jar, -4.8f, -36.2f, 0f, 0.8f);
            map.Props = p.ToArray();
            return map;
        }

        // 3장, 화산. A path climbing north: the stone steps above the mountain gate (3-1), the
        // broad rock halfway up (3-2), the pine ridge along the back-yard wall (3-3 to 3-6) and the
        // back yard with its plum tree (3-7). Every floor is higher than or level with the one
        // south of it, so nothing walked on is ever below the camera's view of another; the gate
        // stands well south of where one starts, and the wall's gateway has no lintel.
        //
        //        hall
        //   ┌───────────┐
        //   │ D 뒤뜰  매화│  3-7            (z 53-64, height 7)
        //   └──┐ ┌──────┘
        //   ═══╛ ╘═══ wall                 (z 49.6, posts either side of the way through)
        //   ┌───────────┐
        //   │ C 솔숲 능선 │ 3-3, 3-4, 3-5, 3-6 (z 37-49, height 7)
        //   └──────┐ ┌──┘ path up (4 -> 7)
        //   ┌──────┘ └──┐
        //   │ B 너른 바위 │ 3-2            (z 17-30, height 4)
        //   └───┐ ┌─────┘ steps (2.2 -> 4)
        //      landing    3-1             (height 2.2)
        //       steps     (0 -> 2.2)
        //     ┌───────┐
        //     │ A 산문 앞 │ start          (height 0)
        //       산문
        public static FieldMap Chapter3()
        {
            var map = new FieldMap
            {
                ChapterLabel = "3장",
                PlaceName = "화산",
                Setting = FieldSetting.Mountain,
                Start = new Vector2(0f, 1.6f),
                Look = new FieldLook
                {
                    SkyTop = new Color(0.6f, 0.66f, 0.72f),
                    SkyHorizon = new Color(0.87f, 0.87f, 0.85f),
                    Fog = new Color(0.82f, 0.83f, 0.83f),
                    FogStart = 26f,
                    FogEnd = 115f,
                },
                WestCliff = new[] { new Vector2(-FieldTuning.HillsideHalfWidth, -24f), new Vector2(-FieldTuning.HillsideHalfWidth, 80f) },
                EastCliff = new[] { new Vector2(FieldTuning.HillsideHalfWidth, -24f), new Vector2(FieldTuning.HillsideHalfWidth, 80f) },
            };

            map.Zones = new[]
            {
                new FieldZone("A", "산문과 돌계단", 0,
                    new FieldRect(-5f, 5f, 0f, 5f, FieldGround.Paving),
                    new FieldRect(-2f, 2f, 5f, 10f, FieldGround.Steps, 0f, 2.2f),
                    new FieldRect(-3.5f, 3.5f, 10f, 13f, FieldGround.Paving, 2.2f, 2.2f),
                    new FieldRect(-2f, 2f, 13f, 17f, FieldGround.Steps, 2.2f, 4f)),
                new FieldZone("B", "중턱 너른 바위", 1,
                    new FieldRect(-8f, 8f, 17f, 30f, FieldGround.Rock, 4f, 4f)),
                new FieldZone("C", "솔숲 능선과 뒤뜰 담", 2,
                    new FieldRect(3f, 6.5f, 30f, 37f, FieldGround.Earth, 4f, 7f),
                    new FieldRect(-9f, 9f, 37f, 49f, FieldGround.Earth, 7f, 7f)),
                new FieldZone("D", "뒤뜰 매화나무", 6,
                    new FieldRect(-1.3f, 1.3f, 49f, 53f, FieldGround.Paving, 7f, 7f),
                    new FieldRect(-8f, 8f, 53f, 64f, FieldGround.Paving, 7f, 7f)),
            };

            map.Gates = new[]
            {
                new FieldGate(1, -2f, 17f, 2f, 17f),
                new FieldGate(2, 3f, 30f, 6.5f, 30f),
                new FieldGate(6, -1.3f, 49.6f, 1.3f, 49.6f),
            };

            map.Targets = new[]
            {
                // 3-1 화산 잠입: the two swordsmen coming down the steps, on the landing.
                new FieldTarget(1, 0f, 11.8f, FieldActorModel.PlumSwordsman, PlumWhite),
                // 3-2 매화검진: the three on the broad rock.
                new FieldTarget(2, 0f, 25f, FieldActorModel.PlumSwordsman, PlumWhite),
                // 3-3 임무서: 칠호 among the pines, where the master's house can be seen.
                new FieldTarget(3, -6f, 42f, FieldActorModel.BlackSwordsman, RivalBlack),
                // 3-4 한 입의 음식: 설아 behind a gap in the wall; the mark is on the ridge side.
                new FieldTarget(4, -5f, 47.6f, FieldActorModel.Ronin, GirlPale, 0.72f).Behind(0f, 2.7f),
                // 3-5 아이를 지키는 자들: the five with their backs to the wall.
                new FieldTarget(5, 5f, 46.8f, FieldActorModel.PlumSwordsman, PlumWhite),
                // 3-6 칠호: before the back-yard gate.
                new FieldTarget(6, 0f, 47.4f, FieldActorModel.BlackSwordsman, RivalBlack),
                // 3-7 낙매검: 육소 under the plum tree.
                new FieldTarget(7, 0f, 62.4f, FieldActorModel.PlumSwordsman, MasterWhite, 1.1f),
            };

            map.Buildings = new[]
            {
                // The mountain gate, well south of where one starts: behind the camera from the plaza on.
                new FieldBuilding(FieldBuildingKind.MountainGate, 0f, -11.5f, 7f, 2f, 4.2f, 1.4f, FieldSide.South, 31),
                // The master's house at the head of the back yard.
                new FieldBuilding(FieldBuildingKind.Hall, 0f, 70f, 11f, 5.5f, 3.4f, 1.8f, FieldSide.South, 32),
                // A small house beside the yard, east (설아's).
                new FieldBuilding(FieldBuildingKind.House, 11f, 59f, 4f, 6f, 2.6f, 1.2f, FieldSide.West, 33),
            };

            var p = new List<FieldProp>();
            void Add(FieldPropKind kind, float x, float z, float yaw = 0f, float size = 1f, int tone = 0)
                => p.Add(new FieldProp(kind, x, z, yaw, size, tone));

            // --- A: plum trees on both sides of the steps, lanterns at the foot. ---
            foreach (float x in new[] { -3.3f, 3.3f })
            {
                Add(FieldPropKind.Plum, x, 6.4f, x * 30f, 1f, 0);
                Add(FieldPropKind.Plum, x * 1.05f, 8.9f, x * 50f, 0.9f, 1);
                Add(FieldPropKind.Plum, x * 1.45f, 11.4f, x * 20f, 1.05f, 0);
                // Higher up they stand back: the broad rock is just above.
                Add(FieldPropKind.Plum, x * 2.75f, 14.6f, x * 40f, 1f, 1);
                Add(FieldPropKind.StoneLantern, x * 1.7f, 4.4f);
                Add(FieldPropKind.Bush, x * 0.9f, 14.8f, 0f, 0.7f);
            }
            Add(FieldPropKind.Rock, -6.5f, 2.2f, 30f, 1.2f);
            Add(FieldPropKind.Rock, 6.8f, 3.4f, 120f, 1f);
            Add(FieldPropKind.Stele, 6.2f, 0.9f, -10f);
            Add(FieldPropKind.Pine, -8.6f, 0.4f, 0f, 1.1f);
            Add(FieldPropKind.Pine, 9.2f, 1.8f, 0f, 1f);

            // --- B: the broad rock, open in the middle; boulders and pines at its rim. ---
            Add(FieldPropKind.Rock, -7.2f, 18.4f, 0f, 1.3f);
            Add(FieldPropKind.Rock, 7.1f, 19.2f, 70f, 1.1f);
            Add(FieldPropKind.Rock, -7.3f, 27.6f, 150f, 1.4f);
            Add(FieldPropKind.Rock, -3.6f, 29.4f, 40f, 0.9f);
            Add(FieldPropKind.StoneLantern, -8.6f, 18.2f);
            Add(FieldPropKind.StoneLantern, 8.6f, 18.2f);
            Add(FieldPropKind.Stele, -8.8f, 23.4f, 90f);
            Add(FieldPropKind.Pine, -9.4f, 20.6f, 0f, 1.1f);
            Add(FieldPropKind.Pine, 9.5f, 24.6f, 0f, 1.2f);
            Add(FieldPropKind.Pine, -9.6f, 29.6f, 0f, 1f);
            Add(FieldPropKind.Plum, 9.4f, 28.4f, 30f, 0.9f, 1);

            // --- C: the pine ridge, its pines at the sides; the wall along its north edge. ---
            foreach (float z in new[] { 37.8f, 41.4f, 44.9f, 48.2f })
            {
                Add(FieldPropKind.Pine, -10.3f, z, 0f, 1f + 0.1f * (z % 3f));
                Add(FieldPropKind.Pine, 10.3f, z + 1.6f, 0f, 1.05f);
            }
            // The hillside below the ridge keeps to rock and brush: anything tall there would stand
            // between the camera and the ridge.
            Add(FieldPropKind.Rock, 0.6f, 34.4f, 20f, 1.2f);
            Add(FieldPropKind.Bush, -2.6f, 32.2f, 0f, 1.1f);
            Add(FieldPropKind.Bush, -6.4f, 34.6f, 0f, 0.9f);
            Add(FieldPropKind.Rock, -7.6f, 39.4f, 60f, 0.8f);
            Add(FieldPropKind.Rock, 7.6f, 38.6f, 10f, 0.7f);
            Add(FieldPropKind.Wall, -5.15f, 49.6f, 0f, 7.7f);
            Add(FieldPropKind.Wall, 5.15f, 49.6f, 0f, 7.7f);
            Add(FieldPropKind.GatePost, -1.6f, 49.6f);
            Add(FieldPropKind.GatePost, 1.6f, 49.6f);
            // A plum behind the wall's west end reaches over it (3-4).
            Add(FieldPropKind.Plum, -8.7f, 51.4f, 20f, 1.15f, 0);

            // --- D: the back yard. ---
            // The plum tree at the head of the yard, north of every floor.
            Add(FieldPropKind.Plum, 0f, 65.2f, 0f, 1.5f, 0);
            Add(FieldPropKind.StoneLantern, -8.6f, 61.6f);
            Add(FieldPropKind.StoneLantern, 8.6f, 61.6f);
            Add(FieldPropKind.Bench, -5.2f, 56.4f, 90f);
            Add(FieldPropKind.Jar, 6.8f, 54.2f, 0f, 0.9f);
            Add(FieldPropKind.Jar, 7f, 55.1f, 0f, 0.75f);
            Add(FieldPropKind.Well, -9.4f, 57.6f);
            Add(FieldPropKind.Bush, 6.8f, 62.8f);
            Add(FieldPropKind.Bush, -7.1f, 54.2f, 0f, 0.8f);
            // Garden beds either side of the way in, behind the wall (not walked).
            Add(FieldPropKind.Bush, -4.4f, 51.8f, 0f, 1.1f);
            Add(FieldPropKind.Bush, 4.2f, 51.6f, 0f, 1f);
            Add(FieldPropKind.Plum, 8.8f, 51.2f, 60f, 0.9f, 1);
            map.Props = p.ToArray();
            return map;
        }

        // How high the bridge's deck is above the bank.
        public const float BridgeHeight = 2f;
    }
}
