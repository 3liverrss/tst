using UnityEngine;
using UnityEngine.SceneManagement; 

public class Start : MonoBehaviour
{
    
    public void StartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }

   
    public void QuitGame()
    {
        Debug.Log("Вихід з гри");
        Application.Quit();
    }
}
