using System;
using UnityEngine;

namespace Farm.Crop
{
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
}