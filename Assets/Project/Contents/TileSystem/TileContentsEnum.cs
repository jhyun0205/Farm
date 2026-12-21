using System;

namespace Farm.GameData.Tile
{
    /// <summary>
    /// 게임 내 타일 수직 레이어 정의 (값이 클수록 위쪽 레이어)
    /// </summary>
    public enum TileLayer : byte
    {
        Ground = 0, // 바닥 (흙, 잔디, 돌길 등)
        Soil = 1, // 경작지 (마른 밭)
        WetSoil = 2, // 젖은 경작지
        Object = 3, // 상단 점유물 (작물, 바위, 나무 등)
        Count, // 레이어 개수 (사용자 정의 레이어 추가 시 자동 증가)
    }

    /// <summary>
    /// 타일의 게임플레이 상호작용 속성 비트 플래그
    /// </summary>
    [Flags]
    public enum TileCategory : int
    {
        None = 0,
        Farmable = 1 << 0, // 1: 괭이로 경작 가능한 바닥
        Waterable = 1 << 1, // 2: 물뿌리개 사용 가능
        Plantable = 1 << 2, // 4: 씨앗 파종 가능
        Breakable = 1 << 3, // 8: 도구로 파괴 가능
        Obstacle = 1 << 4, // 16: 이동 불가 장애물
    }
}
