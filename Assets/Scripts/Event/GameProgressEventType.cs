/// <summary>
/// 게임 이벤트 리스트
/// </summary>
public enum GameProgressEventType
{
    //주사위 리롤 이벤트
    DICE_ROLLED,

    //턴 종료 이벤트
    TURN_ENDED,

    //한 루프(6턴) 종료 이벤트
    LOOP_ENDED,
    
    //게임 재시작 이벤트
    GAME_RESTARTED,
}
