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

        public static IReadOnlyList<FieldMap> All { get; } = new[] { Chapter1() };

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

        // How high the bridge's deck is above the bank.
        public const float BridgeHeight = 2f;
    }
}
