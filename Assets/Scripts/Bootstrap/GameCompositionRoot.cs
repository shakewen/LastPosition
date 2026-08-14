/*
 * 管理一个可玩场景的显式 Feature 装配生命周期，不搜索场景或创建组件。
 */
using UnityEngine;

public abstract class GameCompositionRoot : MonoBehaviour
{
    public bool IsComposed { get; private set; }
    public string LastError { get; private set; }

    private void Start()
    {
        TryCompose();
    }

    private void OnDestroy()
    {
        if (IsComposed)
        {
            ReleaseComposition();
        }
    }

    public bool TryCompose()
    {
        if (IsComposed)
        {
            return true;
        }

        if (!TryComposeFeatures(out string error))
        {
            LastError = error;
            Debug.LogError(error, this);
            return false;
        }

        LastError = string.Empty;
        IsComposed = true;
        return true;
    }

    protected abstract bool TryComposeFeatures(out string error);

    protected virtual void ReleaseComposition()
    {
    }
}
