/*
 * 保存玩家本局已获得的印记，并在新局开始时重置集合。
 */
using LastPosition.Domain.Imprints;
using UnityEngine;

public sealed class PlayerImprintCollection : MonoBehaviour
{
    private ImprintCollection collection = new ImprintCollection();

    public ImprintCollection Collection => collection;

    public void ResetRun()
    {
        collection = new ImprintCollection();
    }
}
