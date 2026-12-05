using UnityEngine;

public class StageSelectionButton : MonoBehaviour
{
    [Header("Selected Stage")]
    [SerializeField] private StageDataSO stage;

    public void SetStage(StageDataSO data)
    {
        stage = data;
    }

    public void SelectAndStart()
    {
        if (stage == null)
        {
            Debug.LogWarning("[StageSelectionButton] No stage is assigned.");
            return;
        }

        StageFlowManager flow = StageFlowManager.Instance;
        if (flow != null)
        {
            flow.SelectStage(stage);
            flow.StartSelectedStage();
        }
    }

    public void SelectOnly()
    {
        if (stage == null)
        {
            Debug.LogWarning("[StageSelectionButton] No stage is assigned.");
            return;
        }

        if (StageFlowManager.Instance != null)
        {
            StageFlowManager.Instance.SelectStage(stage);
        }
    }
}