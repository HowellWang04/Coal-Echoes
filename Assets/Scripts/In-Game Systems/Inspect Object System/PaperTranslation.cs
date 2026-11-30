using System;
using System.Collections.Generic;
using UnityEngine;

// Where the writing sits on both faces of a sheet, such as the map in Room 207, with its English.
// The spots come from the script that drew the sheet, in each face's uv, so the words can be found
// under the pointer while the sheet is inspected, and where they land in a photo of it.
public sealed class PaperTranslation : MonoBehaviour
{
    [Serializable]
    private class Spot
    {
        public string face;
        public string english;
        public Vector2[] corners;   // in the face's uv, around the words in order
    }

    [Serializable]
    private class SpotList
    {
        public Spot[] spots;
    }

    [SerializeField] private TextAsset spotsJson;
    // Unity quads, each seen from its -Z side.
    [SerializeField] private Transform front;
    [SerializeField] private Transform back;

    private Spot[] spots;

    private void Awake()
    {
        spots = JsonUtility.FromJson<SpotList>(spotsJson.text).spots;
    }

    // The face turned toward an eye at this point.
    public Transform FaceSeenFrom(Vector3 eye) =>
        Vector3.Dot(back.forward, eye - back.position) < 0f ? back : front;

    // The English for the words the ray falls on, or null.
    public string FindEnglish(Ray ray)
    {
        Transform face = FaceSeenFrom(ray.origin);
        if (!new Plane(face.forward, face.position).Raycast(ray, out float distance)) return null;
        Vector3 local = face.InverseTransformPoint(ray.GetPoint(distance));
        var uv = new Vector2(local.x + 0.5f, local.y + 0.5f);
        foreach (var spot in SpotsOn(face))
            if (Contains(spot.corners, uv)) return spot.english;
        return null;
    }

    // Where the words on the face toward the camera land in its view, saved with a photo of the sheet.
    public List<PhotoTranslationSpot> Project(Camera cam)
    {
        Transform face = FaceSeenFrom(cam.transform.position);
        var projected = new List<PhotoTranslationSpot>();
        foreach (var spot in SpotsOn(face))
        {
            var corners = new Vector2[spot.corners.Length];
            bool inFront = true;
            for (int i = 0; i < corners.Length && inFront; i++)
            {
                Vector3 view = cam.WorldToViewportPoint(face.TransformPoint(spot.corners[i] - new Vector2(0.5f, 0.5f)));
                inFront = view.z > 0f;
                corners[i] = view;
            }
            if (inFront) projected.Add(new PhotoTranslationSpot { english = spot.english, corners = corners });
        }
        return projected;
    }

    private IEnumerable<Spot> SpotsOn(Transform face)
    {
        string name = face == back ? "back" : "front";
        foreach (var spot in spots)
            if (spot.face == name) yield return spot;
    }

    // The corners go round a convex shape, so a point is inside when it is on the same side of every edge.
    public static bool Contains(Vector2[] corners, Vector2 point)
    {
        float side = 0f;
        for (int i = 0; i < corners.Length; i++)
        {
            Vector2 a = corners[i], b = corners[(i + 1) % corners.Length];
            float cross = (b.x - a.x) * (point.y - a.y) - (b.y - a.y) * (point.x - a.x);
            if (cross == 0f) continue;
            if (side == 0f) side = Mathf.Sign(cross);
            else if (Mathf.Sign(cross) != side) return false;
        }
        return true;
    }
}

// Words in a photo, with the photo's corners at (0, 0) and (1, 1) from the bottom left.
[Serializable]
public class PhotoTranslationSpot
{
    public string english;
    public Vector2[] corners;
}
