// AI-assisted: Codex, 20.12.2026, measure running hems on Sahra's prefab. Reviewer pending.
#if UNITY_EDITOR
using System.Collections;
using Ashes.Gameplay;
using Ashes.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Ashes.Tests
{
    public class GownMotionTests
    {
        [UnityTest]
        public IEnumerator RunningGownsSwingAcrossTheStride()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.localScale = new Vector3(10, 1, 120);
            floor.transform.position = Vector3.down * 0.5f;
            var player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Player/P_Sahra_VRoid.prefab"));
            try
            {
                player.transform.position = Vector3.up * 0.05f;
                var movement = player.GetComponent<PlayerMovement>();
                movement.SetScriptedMove(Vector3.forward, true);
                float smallest = float.MaxValue;
                foreach (int index in new[] { 0, 2 })
                {
                    player.GetComponent<SahraOutfits>().Show(index);
                    var gown = player.GetComponentInChildren<SahraGown>();
                    gown.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    yield return new WaitForSeconds(0.5f);
                    var hem = gown.transform.Find("GownRow12");
                    var waist = gown.transform.Find("GownRow0");
                    Assert.IsNotNull(hem);
                    float low = float.MaxValue, high = float.MinValue;
                    float minTilt = 0f, maxTilt = 0f;
                    for (float end = Time.time + 1.5f; Time.time < end; )
                    {
                        yield return null;
                        float x = Vector3.Dot(hem.position - waist.position, player.transform.right);
                        low = Mathf.Min(low, x);
                        high = Mathf.Max(high, x);
                        float tilt = Vector3.SignedAngle(Vector3.up, hem.up, player.transform.forward);
                        minTilt = Mathf.Min(minTilt, tilt);
                        maxTilt = Mathf.Max(maxTilt, tilt);
                    }
                    Debug.Log($"Gown {index} lateral travel {high - low:F3} m");
                    Debug.Log($"Gown {index} tilt {minTilt:F1} to {maxTilt:F1} degrees");
                    Assert.Less(minTilt, -1f);
                    Assert.Greater(maxTilt, 1f);
                    Assert.Greater(maxTilt - minTilt, 10f);
                    smallest = Mathf.Min(smallest, high - low);
                }
                Assert.Greater(smallest, 0.22f);
            }
            finally
            {
                Object.Destroy(player);
                Object.Destroy(floor);
            }
        }
    }
}
#endif
