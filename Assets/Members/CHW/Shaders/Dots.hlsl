// 명암을 점무늬로 흩뜨릴 때 쓰는 공용 도구. 값은 전부 PixelScreen이 넣어 준다.
#ifndef CELLGAME_DOTS_INCLUDED
#define CELLGAME_DOTS_INCLUDED

float _CellGameDot;      // 도트 한 칸이 화면에서 차지하는 픽셀 수
float _CellGameShade;    // 1이면 명암을 점무늬로 흩뜨린다
float _CellGameLens;     // 가장자리가 어두워지는 정도
float4 _CellGameAnchor;  // 카메라가 지금까지 오른쪽과 위로 지나간 도트 수

/// 화면 픽셀이 몇 번째 도트 칸인지
int2 DotCell(float2 pixel) { return int2(floor(pixel / max(1, _CellGameDot))); }

/// 배경에 붙어 있는 도트 칸. 카메라가 움직여도 배경의 같은 자리는 같은 칸이다
int2 BackdropCell(float2 pixel)
{
    // 화면 픽셀의 세로 번호는 그리는 곳에 따라 위에서부터 세기도 하고 아래에서부터 세기도 한다
    float up = UNITY_MATRIX_VP._m11 > 0 ? 1 : -1;
    #if UNITY_UV_STARTS_AT_TOP
        up = -up;
    #endif
    return DotCell(pixel) + int2(_CellGameAnchor.x, _CellGameAnchor.y * up);
}

/// 도트 칸마다 다른 0~1 문턱값. 명암이 이 값을 넘는 칸만 칠하면 점무늬가 된다. 꺼져 있으면 딱 끊기는 경계가 된다
float DotGate(int2 cell)
{
    const float m[16] = { 0,8,2,10, 12,4,14,6, 3,11,1,9, 15,7,13,5 };
    return _CellGameShade > 0.5 ? (m[(cell.x & 3) + (cell.y & 3) * 4] + 0.5) / 16.0 : 0.5;
}

#endif
