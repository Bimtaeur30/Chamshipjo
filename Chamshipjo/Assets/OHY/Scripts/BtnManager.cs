using UnityEngine;
using UnityEngine.SceneManagement;

namespace OHY.Scripts
{
    public class BtnManager : MonoBehaviour
    {
        private void StartGame()
        {
            // SceneManager.LoadScene(); 씬번호 입력해서 메인씬으로ㄱㄱ
            Debug.Log("다음 씬으로 이동");
        }

        private void ExitGame()
        {
            Application.Quit();
            Debug.Log("게임 창 종료");
        }
    }
}
