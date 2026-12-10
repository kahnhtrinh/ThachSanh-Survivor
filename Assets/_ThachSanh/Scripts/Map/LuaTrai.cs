using UnityEngine;

// Lửa trại bập bùng: ngọn lửa co giãn nhẹ, quầng sáng chập chờn.
public class LuaTrai : MonoBehaviour
{
    public SpriteRenderer flame, glow;
    Vector3 flameScale, glowScale;
    Color glowColor;

    void Start()
    {
        if (flame != null) flameScale = flame.transform.localScale;
        if (glow != null) { glowScale = glow.transform.localScale; glowColor = glow.color; }
    }

    void Update()
    {
        float t = Time.time;
        float flick = Mathf.Sin(t * 13) * .5f + Mathf.Sin(t * 7.3f + 1) * .3f + Mathf.Sin(t * 23 + 2) * .2f;
        if (flame != null)
            flame.transform.localScale = new Vector3(flameScale.x * (1 - .06f * flick), flameScale.y * (1 + .1f * flick), 1);
        if (glow != null)
        {
            glow.transform.localScale = glowScale * (1 + .03f * flick);
            var c = glowColor; c.a *= 1 + .12f * flick; glow.color = c;
        }
    }
}
