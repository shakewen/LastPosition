// 引入 Unity 的基础组件类型。
/*
 * 监听 R 键并重新加载 TestRoom，用于快速重置试玩状态。
 */
using UnityEngine;
// 引入场景重载功能。
using UnityEngine.SceneManagement;

// 仅用于 TestRoom 的按键重置组件。
public sealed class TestRoomReset : MonoBehaviour
{
    // 每帧检查测试房重置按键。
    private void Update()
    {
        // 仅在按下 R 的这一帧触发重置。
        if (!Input.GetKeyDown(KeyCode.R))
        {
            // 未触发时不执行任何操作。
            return;
        }

        // 读取当前正在运行的场景。
        Scene activeScene = SceneManager.GetActiveScene();

        // 场景尚未加入 Build Settings 时无法按索引重载。
        if (activeScene.buildIndex < 0)
        {
            // 输出可定位的配置提示。
            Debug.LogError("TestRoom 必须加入 Build Settings 才能使用 R 重置。", this);
            // 避免传入无效场景索引。
            return;
        }

        // 按当前场景索引重载，恢复场景初始状态。
        SceneManager.LoadScene(activeScene.buildIndex);
    }
}
