
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SceneFlowTest : MonoBehaviour
{
    void Update()
    {
        Gamepad pad = Gamepad.current;

        bool next = pad != null &&
            pad.startButton.wasPressedThisFrame;

        bool restart = pad != null &&
            pad.selectButton.wasPressedThisFrame;

        if (Application.isEditor &&
            Keyboard.current != null)
        {
            next |= Keyboard.current.nKey
                .wasPressedThisFrame;

            restart |= Keyboard.current.rKey
                .wasPressedThisFrame;
        }

        GameFlowManager flow = GameFlowManager.Instance;

        if (next)
        {
            if (SceneManager.GetActiveScene().name
                == "MainMenu")
            {
                flow.StartGame();
            }
            else
            {
                flow.CompleteLevel();
            }
        }

        if (restart)
        {
            flow.RestartLevel();
        }
    }
}

