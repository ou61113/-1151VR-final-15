
using UnityEngine;
using TMPro;
using System.Collections;

public class TransitionController : MonoBehaviour
{
    public TMP_Text transitionText;
    public float transitionTime = 3f;

    IEnumerator Start()
    {
        GameFlowManager flow = GameFlowManager.Instance;

        if (string.IsNullOrEmpty(flow.NextScene))
        {
            transitionText.text =
                "Transition Test Mode";

            yield break;
        }

        transitionText.text =
            "Next World\n\n" + flow.NextScene;

        yield return new WaitForSecondsRealtime(
            transitionTime);

        flow.FinishTransition();
    }
}
