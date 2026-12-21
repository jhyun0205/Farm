using System;
using CoreEngine.GameData;
using Farm.GameData.Crop;
using Newtonsoft.Json;
using UnityEngine;

namespace Farm.Crop
{
    public enum CropGrowthState : byte
    {
        Growing = 0, // 성장 중
        Mature = 1, // 수확 가능
        Rotten = 2  // 방치로 부패
    }

    /// <summary>
    /// 작물 성장·부패 규칙 수치 (향후 기획 변경 시 코드 수정 없이 조정)
    /// </summary>
    [Serializable]
    public struct CropGrowthRuleConfig
    {
        [Tooltip("게임 1일에 해당하는 게임 시간 (기본 24 = 현실 24분)")]
        public float hoursPerGameDay;

        [Tooltip("성숙 후 부패까지 유예 게임 시간 (기본 72 = 3일 / 현실 72분)")]
        public float rotGraceHours;

        [Tooltip("마른 땅(Soil)에서의 성장 배율 (물 필수화 시 0으로 변경)")]
        public float drySoilMultiplier;

        [Tooltip("젖은 땅(WetSoil)에서의 성장 배율")]
        public float wetSoilMultiplier;

        [Tooltip("성숙 후 방치 부패 활성화 여부")]
        public bool enableRotting;

        public static CropGrowthRuleConfig Default => new()
        {
            hoursPerGameDay = 24f,
            rotGraceHours = 72f,
            drySoilMultiplier = 1f,
            wetSoilMultiplier = 1f,
            enableRotting = true
        };
    }

    [Serializable]
    public class CropRuntimeData : IDataToSave
    {
        public int cellX;                  // 설치된 그리드 X 좌표 (SaveDataRepository 복원용)
        public int cellY;                  // 설치된 그리드 Y 좌표
        public CropGrowthState state;      // 현재 생육 상태
        public int growthStage;            // 현재 스프라이트 단계 (0 ~ GrowthStageCount - 1)
        public float growthProgress;       // 정규화 진행도 (0~1)
        public float elapsedGrowthHours;   // 누적 성장 시간 (게임 시간 = 현실 분)
        public float elapsedRotHours;      // 성숙 후 방치 누적 시간
        public int seasonMulIndex;         // 계절별 수확량 배율 테이블 인덱스

        [JsonIgnore]
        public Vector2Int CellPos
        {
            get => new Vector2Int(cellX, cellY);
            set
            {
                cellX = value.x;
                cellY = value.y;
            }
        }
    }

    public class CropInstance : BaseDataInstance<CropRecord, CropRuntimeData>
    {
        public event Action<CropInstance> OnStateChanged;

        public Vector2Int CellPos => RuntimeData.CellPos;
        public CropGrowthState State => RuntimeData.state;
        public int GrowthStage => RuntimeData.growthStage;
        public bool IsMature => RuntimeData.state == CropGrowthState.Mature;
        public bool IsRotten => RuntimeData.state == CropGrowthState.Rotten;

        public CropInstance(CropRecord record, CropRuntimeData runtimeData) : base(record, runtimeData)
        {
        }

        public CropInstance(CropRecord record, Vector2Int cellPos, int seasonMulIndex = 0) : base(record)
        {
            RuntimeData.CellPos = cellPos;
            RuntimeData.state = CropGrowthState.Growing;
            RuntimeData.growthStage = 0;
            RuntimeData.growthProgress = 0f;
            RuntimeData.elapsedGrowthHours = 0f;
            RuntimeData.elapsedRotHours = 0f;
            RuntimeData.seasonMulIndex = seasonMulIndex;
        }

        public Sprite GetCurrentSprite() => Record != null ? Record.GetGrowthSprite(RuntimeData.growthStage) : null;

        /// <summary>
        /// 게임 시간(현실 분) 경과 반영. 시각적 단계나 상태가 실제로 바뀔 때만 OnStateChanged를 발행합니다.
        /// </summary>
        public bool AdvanceHours(float deltaHours, bool isWet, in CropGrowthRuleConfig rule)
        {
            if (Record == null || deltaHours <= 0f || RuntimeData.state == CropGrowthState.Rotten)
            {
                return false;
            }

            float hoursPerDay = Mathf.Max(0.0001f, rule.hoursPerGameDay);
            float totalGrowthHours = Mathf.Max(0.0001f, Record.DaysToMaturity * hoursPerDay);
            float rotGraceHours = Mathf.Max(0.0001f, rule.rotGraceHours);

            CropGrowthState prevState = RuntimeData.state;
            int prevStage = RuntimeData.growthStage;

            float remainingHours = deltaHours;
            float growthMultiplier = isWet ? rule.wetSoilMultiplier : rule.drySoilMultiplier;

            // 1. 성장 단계 진행 (오프라인 점프로 성숙 도달 시 초과 시간은 부패 계산으로 이월)
            if (RuntimeData.state == CropGrowthState.Growing && remainingHours > 0f)
            {
                if (growthMultiplier > 0f)
                {
                    float neededHours = (totalGrowthHours - RuntimeData.elapsedGrowthHours) / growthMultiplier;
                    if (remainingHours >= neededHours)
                    {
                        RuntimeData.elapsedGrowthHours = totalGrowthHours;
                        RuntimeData.state = CropGrowthState.Mature;
                        remainingHours -= neededHours;
                    }
                    else
                    {
                        RuntimeData.elapsedGrowthHours += remainingHours * growthMultiplier;
                        remainingHours = 0f;
                    }
                }
                else
                {
                    // 마른 땅에서 성장이 정지되는 규칙일 때는 부패로 넘어가지 않음
                    remainingHours = 0f;
                }
            }

            // 2. 성숙 후 방치 부패 진행
            if (RuntimeData.state == CropGrowthState.Mature && rule.enableRotting && remainingHours > 0f)
            {
                RuntimeData.elapsedRotHours += remainingHours;
                if (RuntimeData.elapsedRotHours >= rotGraceHours)
                {
                    RuntimeData.elapsedRotHours = rotGraceHours;
                    RuntimeData.state = CropGrowthState.Rotten;
                }
            }

            // 3. 진행도 및 스프라이트 단계 갱신
            RuntimeData.growthProgress = Mathf.Clamp01(RuntimeData.elapsedGrowthHours / totalGrowthHours);

            int maxStage = Mathf.Max(0, Record.GrowthStageCount - 1);
            if (RuntimeData.state == CropGrowthState.Growing)
            {
                int calculated = Mathf.FloorToInt(RuntimeData.growthProgress * maxStage);
                RuntimeData.growthStage = maxStage > 0 ? Mathf.Min(calculated, maxStage - 1) : 0;
            }
            else
            {
                RuntimeData.growthStage = maxStage;
            }

            bool visuallyChanged = prevState != RuntimeData.state || prevStage != RuntimeData.growthStage;
            if (visuallyChanged)
            {
                OnStateChanged?.Invoke(this);
            }

            return visuallyChanged;
        }
    }
}
