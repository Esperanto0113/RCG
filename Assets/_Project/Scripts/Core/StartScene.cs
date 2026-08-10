using UnityEngine;
using UnityEngine.SceneManagement;

// 역할: 시작 화면 버튼에서 실제 게임 씬으로 넘어가게 하는 간단한 씬 전환 스크립트입니다.
public class StartScene : MonoBehaviour
{
    public void ChangeScene()
    {
        // Build Settings에 등록된 SampleScene을 이름으로 불러옵니다.
        SceneManager.LoadScene("SampleScene");
        //test
    }
}
