// Saves the main scene after the move. The terrain is unchanged, so no Main/Draft sync or heat haze refresh is needed.
// Run through Unity MCP execute_code after verify.cs, then run verify.cs again to record sceneSaved.
var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Main Game Scene.unity");
if (EditorApplication.isPlaying) throw new System.Exception("Edit mode required.");
if (GameObject.Find("CablewayTower_09") != null || GameObject.Find("CablewayTower_10") != null) throw new System.Exception("Tower replacement incomplete.");
if (!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene)) throw new System.Exception("Scene save failed.");
return new { scene = scene.path, saved = !scene.isDirty };
