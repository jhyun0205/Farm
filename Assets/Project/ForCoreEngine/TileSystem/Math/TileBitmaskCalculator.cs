using CoreEngine.TileSystem.Contracts;
using UnityEngine;

namespace CoreEngine.TileSystem.Math
{
    /// <summary>
    /// 4방향(16타일) 및 8방향 대각선 게이팅(47타일 Blob) 비트마스크 계산기
    /// </summary>
    public static class TileBitmaskCalculator
    {
        private const byte BIT_N = 1 << 0; // 1   (0000_0001)
        private const byte BIT_NE = 1 << 1; // 2   (0000_0010)
        private const byte BIT_E = 1 << 2; // 4   (0000_0100)
        private const byte BIT_SE = 1 << 3; // 8   (0000_1000)
        private const byte BIT_S = 1 << 4; // 16  (0001_0000)
        private const byte BIT_SW = 1 << 5; // 32  (0010_0000)
        private const byte BIT_W = 1 << 6; // 64  (0100_0000)
        private const byte BIT_NW = 1 << 7; // 128 (1000_0000)

        // 직교 4방향 일괄 추출 마스크 (0101_0101 = 85)
        private const byte BITMASK_NESW = BIT_N | BIT_E | BIT_S | BIT_W;

        // 대각선 게이팅 검증용 복합 마스크 (양옆 직교 2방향 + 해당 대각선 1방향)
        private const byte BITMASK_NE = BIT_N | BIT_E | BIT_NE;
        private const byte BITMASK_SE = BIT_E | BIT_S | BIT_SE;
        private const byte BITMASK_SW = BIT_S | BIT_W | BIT_SW;
        private const byte BITMASK_NW = BIT_W | BIT_N | BIT_NW;

        // 8방향 원시 비트마스크(0~255)를 게이팅 결과에 맞는 스프라이트 배열 인덱스(0~46)로 즉시 변환하는 룩업 테이블
        private static readonly byte[] Blob47LookupTable = InitializeBlob47Lookup();

        /// <summary>
        /// 외부에서 명시적인 Enum을 사용해 특정 방향의 오프셋을 안전하게 가져오기
        /// </summary>
        public static Vector2Int GetOffset(GridDirection direction)
        {
            return TileDirections.Clockwise8[(int)direction];
        }

        /// <summary>
        /// 룰 타입과 주변 8방향 원시 비트 상태를 받아 압축된 연속 스프라이트 인덱스를 반환
        /// </summary>
        public static byte ComputeMaskIndex(BitmaskRuleType ruleType, byte raw8BitMask)
        {
            if (ruleType == BitmaskRuleType.None) return 0;

            // 4방향 모드 (Cardinal4: 0 ~ 15 연속 인덱스 반환)
            // 짝수 자리(0, 2, 4, 6번 비트)에 퍼져 있는 직교 비트를 우측 시프트하여 0, 1, 2, 3번 비트로 압축
            if (ruleType == BitmaskRuleType.Cardinal4)
            {
                return (byte)(
                    (raw8BitMask & BIT_N) |
                    ((raw8BitMask & BIT_E) >> 1) |
                    ((raw8BitMask & BIT_S) >> 2) |
                    ((raw8BitMask & BIT_W) >> 3)
                );
            }

            // 8방향 대각선 게이팅 모드 (Blob8: 0 ~ 46 연속 인덱스 반환)
            // LUT 2차 패스에 게이팅 결과가 사전 반영되어 있으므로 원시 마스크로 직접 조회
            return Blob47LookupTable[raw8BitMask];
        }

        /// <summary>
        /// 양옆 직교 타일이 모두 켜져 있을 때만 대각선 비트를 인정하는 게이팅 필터
        /// </summary>
        public static byte ApplyDiagonalGating(byte raw8BitMask)
        {
            int nesw = raw8BitMask & BITMASK_NESW;

            bool ne = (raw8BitMask & BITMASK_NE) == BITMASK_NE;
            bool se = (raw8BitMask & BITMASK_SE) == BITMASK_SE;
            bool sw = (raw8BitMask & BITMASK_SW) == BITMASK_SW;
            bool nw = (raw8BitMask & BITMASK_NW) == BITMASK_NW;

            return (byte)(nesw
                        | (ne ? BIT_NE : 0)
                        | (se ? BIT_SE : 0)
                        | (sw ? BIT_SW : 0)
                        | (nw ? BIT_NW : 0));
        }

        private static byte[] InitializeBlob47Lookup()
        {
            // 타일셋 00~46 스프라이트 번호 순서와 1:1 일치하는 게이팅 완료 47패턴 테이블
            byte[] orderedPatterns =
            {
                0,                                                                              // 00: 단독
                BIT_N,                                                                          // 01: N
                BIT_E,                                                                          // 02: E
                BIT_S,                                                                          // 03: S
                BIT_W,                                                                          // 04: W
                BIT_N | BIT_S,                                                                  // 05: N, S
                BIT_E | BIT_W,                                                                  // 06: E, W
                BIT_N | BIT_E,                                                                  // 07: N, E
                BIT_N | BIT_E | BIT_NE,                                                         // 08: N, E, NE
                BIT_E | BIT_S,                                                                  // 09: E, S
                BIT_E | BIT_S | BIT_SE,                                                         // 10: E, S, SE
                BIT_S | BIT_W,                                                                  // 11: S, W
                BIT_S | BIT_W | BIT_SW,                                                         // 12: S, W, SW
                BIT_N | BIT_W,                                                                  // 13: N, W
                BIT_N | BIT_W | BIT_NW,                                                         // 14: N, W, NW
                BIT_N | BIT_E | BIT_S,                                                          // 15: N, E, S
                BIT_N | BIT_E | BIT_S | BIT_NE,                                                 // 16: N, E, S, NE
                BIT_N | BIT_E | BIT_S | BIT_SE,                                                 // 17: N, E, S, SE
                BIT_N | BIT_E | BIT_S | BIT_NE | BIT_SE,                                        // 18: N, E, S, NE, SE
                BIT_E | BIT_S | BIT_W,                                                          // 19: E, S, W
                BIT_E | BIT_S | BIT_W | BIT_SE,                                                 // 20: E, S, W, SE
                BIT_E | BIT_S | BIT_W | BIT_SW,                                                 // 21: E, S, W, SW
                BIT_E | BIT_S | BIT_W | BIT_SE | BIT_SW,                                        // 22: E, S, W, SE, SW
                BIT_N | BIT_S | BIT_W,                                                          // 23: N, S, W
                BIT_N | BIT_S | BIT_W | BIT_SW,                                                 // 24: N, S, W, SW
                BIT_N | BIT_S | BIT_W | BIT_NW,                                                 // 25: N, S, W, NW
                BIT_N | BIT_S | BIT_W | BIT_SW | BIT_NW,                                        // 26: N, S, W, SW, NW
                BIT_N | BIT_E | BIT_W,                                                          // 27: N, E, W
                BIT_N | BIT_E | BIT_W | BIT_NW,                                                 // 28: N, E, W, NW
                BIT_N | BIT_E | BIT_W | BIT_NE,                                                 // 29: N, E, W, NE
                BIT_N | BIT_E | BIT_W | BIT_NE | BIT_NW,                                        // 30: N, E, W, NE, NW
                BIT_N | BIT_E | BIT_S | BIT_W,                                                  // 31: N, E, S, W
                BIT_N | BIT_E | BIT_S | BIT_W | BIT_NE,                                         // 32: N, E, S, W, NE
                BIT_N | BIT_E | BIT_S | BIT_W | BIT_SE,                                         // 33: N, E, S, W, SE
                BIT_N | BIT_E | BIT_S | BIT_W | BIT_SW,                                         // 34: N, E, S, W, SW
                BIT_N | BIT_E | BIT_S | BIT_W | BIT_NW,                                         // 35: N, E, S, W, NW
                BIT_N | BIT_E | BIT_S | BIT_W | BIT_NE | BIT_SE,                                // 36: N, E, S, W, NE, SE
                BIT_N | BIT_E | BIT_S | BIT_W | BIT_SE | BIT_SW,                                // 37: N, E, S, W, SE, SW
                BIT_N | BIT_E | BIT_S | BIT_W | BIT_SW | BIT_NW,                                // 38: N, E, S, W, SW, NW
                BIT_N | BIT_E | BIT_S | BIT_W | BIT_NE | BIT_NW,                                // 39: N, E, S, W, NE, NW
                BIT_N | BIT_E | BIT_S | BIT_W | BIT_NE | BIT_SW,                                // 40: N, E, S, W, NE, SW
                BIT_N | BIT_E | BIT_S | BIT_W | BIT_SE | BIT_NW,                                // 41: N, E, S, W, SE, NW
                BIT_N | BIT_E | BIT_S | BIT_W | BIT_NE | BIT_SE | BIT_SW,                       // 42: N, E, S, W, NE, SE, SW
                BIT_N | BIT_E | BIT_S | BIT_W | BIT_SE | BIT_SW | BIT_NW,                       // 43: N, E, S, W, SE, SW, NW
                BIT_N | BIT_E | BIT_S | BIT_W | BIT_NE | BIT_SW | BIT_NW,                       // 44: N, E, S, W, NE, SW, NW
                BIT_N | BIT_E | BIT_S | BIT_W | BIT_NE | BIT_SE | BIT_NW,                       // 45: N, E, S, W, NE, SE, NW
                BIT_N | BIT_E | BIT_S | BIT_W | BIT_NE | BIT_SE | BIT_SW | BIT_NW               // 46: ALL
            };

            byte[] table = new byte[256];

            // 1차 패스: 타일셋 번호 순서대로 47개 순수 유효 패턴의 인덱스를 등록
            for (byte spriteIndex = 0; spriteIndex < orderedPatterns.Length; spriteIndex++)
            {
                byte validPattern = orderedPatterns[spriteIndex];
                table[validPattern] = spriteIndex;
            }

            // 2차 패스: 게이팅으로 잘려나갈 비트가 섞인 나머지 입력값들도 동일한 스프라이트 인덱스로 매핑
            for (int i = 0; i < 256; i++)
            {
                byte gated = ApplyDiagonalGating((byte)i);
                table[i] = table[gated];
            }

            return table;
        }
    }
}
