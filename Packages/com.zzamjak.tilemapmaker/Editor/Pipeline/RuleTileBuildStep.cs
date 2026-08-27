using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// 규칙 표와 임포트된 스프라이트로부터 RuleTile 과 베이스 Tile 애셋을 생성한다.
    /// </summary>
    public static class RuleTileBuildStep
    {
        /// <summary>스텝 실행. 실패 시 Report 에 오류를 남기고 false 를 반환한다.</summary>
        public static bool Execute(ImportContext context)
        {
            AssetPathUtility.EnsureFolderExists(context.TilesFolder);

            if (!BuildRuleTile(context))
            {
                return false;
            }

            BuildBaseTile(context);
            return true;
        }

        // ── RuleTile ────────────────────────────────────────────────

        /// <summary>signature 별로 슬롯을 묶어 RuleTile 을 만든다.</summary>
        private static bool BuildRuleTile(ImportContext context)
        {
            TilesetRuleTable table = context.RuleTable;

            // 같은 signature 를 가진 슬롯(= 변형)을 하나의 규칙으로 묶는다.
            List<RuleGroup> groups = GroupBySignature(context);
            if (groups.Count == 0)
            {
                context.Report.Error("스프라이트가 연결된 규칙이 하나도 없습니다.");
                return false;
            }

            // RuleTile 은 위에서부터 먼저 일치하는 규칙을 사용하므로(first match wins)
            // 조건이 많이 지정된(= 더 구체적인) 규칙을 앞에 둔다.
            groups.Sort((a, b) =>
            {
                int bySpecificity = b.SpecifiedCount.CompareTo(a.SpecifiedCount);
                return bySpecificity != 0 ? bySpecificity : a.OrderKey.CompareTo(b.OrderKey);
            });

            RuleTile ruleTile = ScriptableObject.CreateInstance<RuleTile>();
            ruleTile.m_DefaultColliderType = context.Settings.ColliderType;

            RuleGroup fillGroup = groups.FirstOrDefault(g => g.Signature == 255);
            if (fillGroup != null && fillGroup.Sprites.Count > 0)
            {
                ruleTile.m_DefaultSprite = fillGroup.Sprites[0];
            }
            else
            {
                context.Report.Warn("채움(sig=255) 스프라이트를 찾지 못해 Default Sprite 를 비워 둡니다.");
            }

            foreach (RuleGroup group in groups)
            {
                ruleTile.m_TilingRules.Add(CreateTilingRule(group, context.Settings.ColliderType));
            }

            string assetPath = AssetPathUtility.Combine(
                context.TilesFolder, context.TilesetName + "_RuleTile.asset");

            assetPath = AssetDatabase.GenerateUniqueAssetPath(assetPath);
            AssetDatabase.CreateAsset(ruleTile, assetPath);
            AssetDatabase.SaveAssets();

            context.RuleTileAsset = ruleTile;
            context.Report.TrackCreated(assetPath);
            context.Report.Step(
                $"RuleTile 생성: {assetPath} (규칙 {groups.Count}개 / 스프라이트 {groups.Sum(g => g.Sprites.Count)}개)");

            ValidateCoverage(groups, context);
            return true;
        }

        /// <summary>signature 가 같은 슬롯들을 하나의 규칙 그룹으로 묶는다.</summary>
        private static List<RuleGroup> GroupBySignature(ImportContext context)
        {
            Dictionary<int, RuleGroup> map = new Dictionary<int, RuleGroup>();
            List<RuleGroup> ordered = new List<RuleGroup>();
            List<string> missing = new List<string>();

            foreach (TileSlotDefinition slot in context.RuleTable.Slots)
            {
                if (!context.SlotSprites.TryGetValue(slot.Index, out Sprite sprite) || sprite == null)
                {
                    missing.Add(slot.FileName);
                    continue;
                }

                if (!map.TryGetValue(slot.Signature, out RuleGroup group))
                {
                    group = new RuleGroup
                    {
                        Signature = slot.Signature,
                        Neighbors = slot.Neighbors,
                        SpecifiedCount = slot.SpecifiedCount(),
                        OrderKey = slot.Index
                    };

                    map[slot.Signature] = group;
                    ordered.Add(group);
                }

                group.Sprites.Add(sprite);
            }

            if (missing.Count > 0)
            {
                context.Report.Warn(
                    $"스프라이트가 없어 규칙에서 제외된 슬롯 {missing.Count}개: " +
                    string.Join(", ", missing.Take(8)) + (missing.Count > 8 ? " ..." : string.Empty));
            }

            return ordered;
        }

        /// <summary>규칙 그룹 하나를 RuleTile 의 TilingRule 로 변환한다.</summary>
        private static RuleTile.TilingRule CreateTilingRule(RuleGroup group, Tile.ColliderType colliderType)
        {
            RuleTile.TilingRule rule = new RuleTile.TilingRule
            {
                m_Sprites = group.Sprites.ToArray(),
                m_ColliderType = colliderType,
                m_Output = group.Sprites.Count > 1
                    ? RuleTile.TilingRuleOutput.OutputSprite.Random
                    : RuleTile.TilingRuleOutput.OutputSprite.Single,
                m_PerlinScale = 0.5f,
                m_AnimationSpeed = 1f
            };

            // 리스트를 새로 만들어 기본값(3x3 전부 지정) 잔재를 남기지 않는다.
            rule.m_Neighbors = new List<int>();
            rule.m_NeighborPositions = new List<Vector3Int>();

            for (int dir = 0; dir < NeighborDirection.Count; dir++)
            {
                int state = group.Neighbors[dir];

                // Any 는 규칙에 등록하지 않는다.
                // 의미 없는 대각을 This/Not 으로 고정하면 매칭이 실패한다.
                if (state == NeighborState.Any)
                {
                    continue;
                }

                rule.m_NeighborPositions.Add(NeighborDirection.Offsets[dir]);
                rule.m_Neighbors.Add(state);
            }

            return rule;
        }

        /// <summary>
        /// 0~255 의 모든 이웃 조합에 대해 일치하는 규칙이 존재하는지 검사한다.
        /// 빠진 조합이 있으면 그 상황에서 Default Sprite 가 그대로 노출되므로 경고한다.
        /// </summary>
        private static void ValidateCoverage(List<RuleGroup> groups, ImportContext context)
        {
            List<int> uncovered = new List<int>();

            for (int mask = 0; mask <= 255; mask++)
            {
                bool matched = false;

                foreach (RuleGroup group in groups)
                {
                    if (Matches(group.Neighbors, mask))
                    {
                        matched = true;
                        break;
                    }
                }

                if (!matched)
                {
                    uncovered.Add(mask);
                }
            }

            if (uncovered.Count == 0)
            {
                context.Report.Step("규칙 검증: 256개 이웃 조합 전부 매칭 확인");
                return;
            }

            context.Report.Warn(
                $"규칙 검증: {uncovered.Count}개 이웃 조합이 어떤 규칙에도 매칭되지 않습니다 " +
                $"(예: sig={string.Join(", ", uncovered.Take(8))}{(uncovered.Count > 8 ? " ..." : string.Empty)}). " +
                "해당 상황에서는 Default Sprite 가 사용됩니다.");
        }

        /// <summary>이웃 상태 배열이 주어진 비트마스크와 일치하는지 검사한다.</summary>
        private static bool Matches(int[] neighbors, int mask)
        {
            for (int dir = 0; dir < NeighborDirection.Count; dir++)
            {
                int state = neighbors[dir];
                if (state == NeighborState.Any)
                {
                    continue;
                }

                bool on = (mask & NeighborDirection.Bits[dir]) != 0;
                if (state == NeighborState.This && !on)
                {
                    return false;
                }

                if (state == NeighborState.NotThis && on)
                {
                    return false;
                }
            }

            return true;
        }

        // ── 베이스 Tile ─────────────────────────────────────────────

        /// <summary>tile_base.png 로 일반 Tile 애셋을 만든다. RuleTile 규칙에는 포함하지 않는다.</summary>
        private static void BuildBaseTile(ImportContext context)
        {
            if (context.BaseSprite == null)
            {
                return;
            }

            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = context.BaseSprite;
            tile.colliderType = Tile.ColliderType.None;
            tile.color = Color.white;

            string assetPath = AssetPathUtility.Combine(
                context.TilesFolder, context.TilesetName + "_BaseTile.asset");

            assetPath = AssetDatabase.GenerateUniqueAssetPath(assetPath);
            AssetDatabase.CreateAsset(tile, assetPath);
            AssetDatabase.SaveAssets();

            context.BaseTileAsset = tile;
            context.Report.TrackCreated(assetPath);
            context.Report.Step($"베이스 Tile 생성: {assetPath}");
        }

        /// <summary>같은 signature 를 공유하는 슬롯 묶음.</summary>
        private sealed class RuleGroup
        {
            public int Signature;
            public int[] Neighbors;
            public int SpecifiedCount;
            public int OrderKey;
            public readonly List<Sprite> Sprites = new List<Sprite>();
        }
    }
}
