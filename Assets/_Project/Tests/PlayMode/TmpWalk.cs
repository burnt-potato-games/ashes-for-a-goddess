using System; using System.Collections; using System.IO; using System.Linq; using Ashes.Core; using Ashes.Gameplay; using Ashes.Player; using Ashes.Level;
using NUnit.Framework; using UnityEngine; using UnityEngine.AI; using UnityEngine.SceneManagement; using UnityEngine.TestTools; using Object=UnityEngine.Object;
public class TmpWalk {
 static void L(string s)=>Debug.Log("[WALK] "+s);
 static IEnumerator W(float s){ float e=Time.realtimeSinceStartup+s; while(Time.realtimeSinceStartup<e) yield return null; }
 static void P(string n, Vector3 a, Vector3 b){ bool sa=NavMesh.SamplePosition(a,out var ha,3f,NavMesh.AllAreas), sb=NavMesh.SamplePosition(b,out var hb,3f,NavMesh.AllAreas); if(!sa||!sb){ L(n+": off mesh a "+sa+" b "+sb); return; } var path=new NavMeshPath(); NavMesh.CalculatePath(ha.position,hb.position,NavMesh.AllAreas,path); var last=path.corners.Length>0?path.corners[path.corners.Length-1]:ha.position; L(n+": "+path.status+" corners "+path.corners.Length+" ends "+last.ToString("F1")+" (wanted "+hb.position.ToString("F1")+")"); }
 [UnityTest][Timeout(900000)] public IEnumerator Go(){
  LogAssert.ignoreFailingMessages=true; string dir=Path.Combine(Path.GetTempPath(),"AshesWalk_"+Guid.NewGuid().ToString("N")); GameManager.StartFreshInEditor=true;
  SceneManager.sceneLoaded+=(a,b)=>{ var g0=Object.FindFirstObjectByType<GameManager>(); if(g0!=null) g0.UseSaveFolder(dir); };
  SceneManager.LoadScene("Palace"); for(int i=0;i<90&&Object.FindFirstObjectByType<SwingDoor>()==null;i++) yield return W(1); yield return W(4);
  var g=GameManager.Instance; g.Flow.StartChapter(3); yield return W(6); g.CompleteIntro(); yield return W(6);
  foreach (var y in new[]{-383.4f,-384f,-384.5f,-385f,-385.5f,-386f,-387.2f}) { bool ok=NavMesh.SamplePosition(new Vector3(2.2f,-48.9f,y),out var h,0.3f,NavMesh.AllAreas); L("mesh at z "+y+": "+ok+(ok?" "+h.position.ToString("F2"):"")); }
  P("throne floor->room", new Vector3(1.8f,-56.9f,-357f), new Vector3(2.4f,-48.9f,-394f)); P("hall floor->room", new Vector3(1.6f,-56.9f,-350f), new Vector3(2.4f,-48.9f,-394f));
  var court=new Vector3(2f,-62.9f,-313f); var throne=new Vector3(4f,-57.9f,-345f); var room=new Vector3(2.4f,-48.9f,-394f);
  var th=Object.FindObjectsByType<KingSeat>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault(); Vector3 foot = th&&th.Throne? th.Throne.position+th.Throne.forward*4.5f : throne;
  P("courtyard->throne hall", court, throne); P("throne foot->hall", foot, throne); P("throne hall->king's room", throne, room); P("courtyard->king's room", court, room);
  var door=GameObject.Find("Vashir_Room_Door"); L("door "+(door?door.transform.position.ToString("F1"):"none")); if(door){ P("hall->door", throne, door.transform.position); P("door->room", door.transform.position, room); }
  foreach (var n in new[]{"Place_HallEntrance","Place_SahraDoor","Place_ZafirRoom","Place_PracticeRoom","Place_TrapZafir","Place_TempleStart"}) P("courtyard->"+n, court, StoryPlaces.At(n));
  try{Directory.Delete(dir,true);}catch{} L("done");
 }}
