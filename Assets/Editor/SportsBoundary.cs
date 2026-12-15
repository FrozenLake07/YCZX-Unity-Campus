using UnityEngine;

// Collision for fine wire and nylon mesh that are thinner than the triangle cutoff.
// The root must use the same coordinate frame as the campus geometry (one unit per metre).
public static class SportsBoundary
{
    const string GroupName = "体育区 · 围网与球网碰撞";

    public static void Install(Transform root)
    {
        if (root && root.Find(GroupName)) return;
        var group = new GameObject(GroupName);
        group.transform.SetParent(root, false);

        // The centre lines match the posts in east6_edge and grounds8.
        Horizontal(group, -63.393f, 122.170f, 258.766f, 3.691f);
        Horizontal(group, -97.810f, 122.063f, 124.037f, 3.716f);
        Horizontal(group, -97.810f, 127.785f, 241.696f, 3.716f);
        Vertical(group, 122.063f, -97.730f, -89.680f, 3.840f);
        Vertical(group, 122.063f, -87.280f, -64.100f, 3.840f);
        Vertical(group, 258.781f, -98.125f, -63.450f, 3.681f);
        Vertical(group, 258.033f, -249.440f, -98.100f, 3.826f);

        // Folded green railings, leaving both entrances to the eastern hard courts
        // and the west walkway between the bamboo and the badminton wing open.
        Vertical(group, 139.805f, -99.714f, -97.810f, 2.595f);
        Vertical(group, 139.805f, -118.780f, -104.068f, 2.595f);
        Vertical(group, 241.695f, -102.730f, -97.810f, 2.553f);
        Vertical(group, 241.695f, -186.390f, -105.622f, 2.553f);
        Vertical(group, 241.695f, -243.600f, -189.249f, 2.553f);

        // The six nets share a 45 degree local frame with the hall.
        var nets = new GameObject("羽毛球馆 · 六片球网");
        nets.transform.SetParent(group.transform, false);
        nets.transform.localPosition = new Vector3(103.83f, 0, -124.683f);
        nets.transform.localRotation = Quaternion.Euler(0, 45, 0);
        for (int row = 0; row < 2; ++row)
        for (int i = -1; i <= 1; ++i)
        {
            var barrier = nets.AddComponent<BoxCollider>();
            barrier.center = new Vector3(-8.141f + row * 15.788f, 1.2825f, i * 8.112f);
            barrier.size = new Vector3(.052f, .751f, 6.138f);
        }
    }

    static void Horizontal(GameObject go, float z, float left, float right, float top)
    {
        var panel = go.AddComponent<BoxCollider>();
        panel.center = new Vector3((left + right) * .5f, (top - .45f) * .5f, z);
        panel.size = new Vector3(right - left, top + .45f, .086f);
    }

    static void Vertical(GameObject go, float x, float south, float north, float top)
    {
        var panel = go.AddComponent<BoxCollider>();
        panel.center = new Vector3(x, (top - .45f) * .5f, (north + south) * .5f);
        panel.size = new Vector3(.086f, top + .45f, north - south);
    }
}
