using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad] public static class VerifyCampaign
{
 static VerifyCampaign(){EditorApplication.update+=Tick;}
 public static void Run(){
 if(!Application.isBatchMode)throw new System.InvalidOperationException("For isolated batch tests only.");
  EditorSceneManager.OpenScene(EditorBuildSettings.scenes[0].path);
  SessionState.SetBool("RunCampaign",true);
  EditorApplication.isPlaying=true;
 }
 static void Tick(){
  if(!SessionState.GetBool("RunCampaign",false)||!EditorApplication.isPlaying||EditorApplication.isCompiling||Time.frameCount<3)return;
  SessionState.SetBool("RunCampaign",false);
  new GameObject("QA").AddComponent<CampaignTest>();
 }
}