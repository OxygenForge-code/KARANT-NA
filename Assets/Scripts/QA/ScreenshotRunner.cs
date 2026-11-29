using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class ScreenshotRunner : MonoBehaviour
{
    string dir;
    int shots;

    public static void MaybeCreate()
    {
        string d = GameManager.ArgValue("-shots");
        if (d == null) return;
        GameObject go = new GameObject("ScreenshotRunner");
        ScreenshotRunner r = go.AddComponent<ScreenshotRunner>();
        r.dir = d;
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(dir);
        yield return new WaitForSeconds(2.5f);
        yield return Shot("00_spawn");

        for (int i = 1; i <= 3; i++)
        {
            RotatePlayer(80f);
            yield return new WaitForSeconds(0.8f);
            yield return Shot("0" + i + "_turn");
        }

        if (GameManager.I.Level != null)
        {
            Vector3 cpos, cdir;
            GameManager.I.Level.TryGetCorridor(out cpos, out cdir);
            Teleport(cpos, BestFacing(cpos));
            yield return new WaitForSeconds(1f);
            yield return Shot("20_corridor");

            if (GameManager.I.Level.Rooms.Count > 0)
            {
                Vector3 rp = GameManager.I.Level.RoomCenter(GameManager.I.Level.Rooms[0]);
                Teleport(rp, BestFacing(rp));
                yield return new WaitForSeconds(1f);
                yield return Shot("21_room");
            }

            if (GameManager.I.Enemy != null)
            {
                Vector3 eye = GameManager.I.Player.transform.position;
                Vector3 fwd = GameManager.I.Player.transform.forward;
                GameManager.I.Enemy.WarpTo(eye + fwd * 3.5f);
                GameManager.I.Enemy.enabled = false;
                yield return new WaitForSeconds(0.8f);
                yield return Shot("22_enemy");
                GameManager.I.Enemy.enabled = true;
            }

            GameManager.I.Player.Torch.ForceOff();
            yield return new WaitForSeconds(1.2f);
            yield return Shot("23_dark");
            GameManager.I.Player.Torch.Toggle();
        }

        yield return Overhead();
        Debug.Log("SCREENSHOTS DONE shots=" + shots);
        Application.Quit();
    }

    void Teleport(Vector3 pos, Vector3 facing)
    {
        
        GameManager.I.Player.Teleport(pos + Vector3.up * 0.05f);
        GameManager.I.Player.transform.rotation = Quaternion.LookRotation(facing);
    }

    Vector3 BestFacing(Vector3 origin)
    {
        Vector3 eye = origin + Vector3.up * 1.6f;
        Vector3 best = Vector3.forward;
        float bestDist = -1f;
        for (int i = 0; i < 8; i++)
        {
            Vector3 d = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
            RaycastHit h;
            float dist = Physics.Raycast(eye, d, out h, 60f) ? h.distance : 60f;
            if (dist > bestDist) { bestDist = dist; best = d; }
        }
        return best;
    }

    void RotatePlayer(float degrees)
    {
        GameManager.I.Player.transform.Rotate(0f, degrees, 0f);
    }

    IEnumerator Shot(string name)
    {
        shots++;
        string path = Path.Combine(dir, name + ".png");
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(path);
        yield return null;
        yield return null;
        yield return null;
        Debug.Log("SHOT " + path);
        if (File.Exists(path))
        {
            Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(File.ReadAllBytes(path));
            Color[] px = t.GetPixels();
            double sum = 0;
            for (int i = 0; i < px.Length; i++) sum += px[i].grayscale;
            Debug.Log("SHOTSTAT " + name + " avg=" + (sum / px.Length).ToString("F3"));
            Object.Destroy(t);
        }
    }

    IEnumerator Overhead()
    {
        bool fog = RenderSettings.fog;
        RenderSettings.fog = false;

        List<GameObject> ceilings = new List<GameObject>();
        foreach (MeshRenderer mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            if (mr.name.StartsWith("Ceiling")) { mr.gameObject.SetActive(false); ceilings.Add(mr.gameObject); }

        Vector3 center = GameManager.I.Level != null ? GameManager.I.Level.Center : Vector3.zero;
        GameObject camGo = new GameObject("QACam");
        Camera cam = camGo.AddComponent<Camera>();
        camGo.transform.position = center + Vector3.up * 64f;
        camGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.5f;
        cam.farClipPlane = 200f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = false;

        Light sun = camGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 0.8f;
        sun.shadows = LightShadows.None;
        camGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        GameManager.I.Player.Cam.enabled = false;
        yield return new WaitForSeconds(0.6f);
        yield return new WaitForEndOfFrame();
        yield return Shot("99_overhead");
        GameManager.I.Player.Cam.enabled = true;

        RenderSettings.fog = fog;
        for (int i = 0; i < ceilings.Count; i++) if (ceilings[i] != null) ceilings[i].SetActive(true);
        Object.Destroy(camGo);
    }
}
