using UnityEditor;

// Runs Tools > Neon Pong > Build Everything once, then deletes itself.
[InitializeOnLoad]
static class AutoBuildOnce
{
    static AutoBuildOnce()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            AssetDatabase.DeleteAsset("Assets/Editor/AutoBuildOnce.cs");
            GameBuilder.BuildAll();
        };
    }
}
