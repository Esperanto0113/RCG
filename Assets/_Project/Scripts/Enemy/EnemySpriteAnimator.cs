using UnityEngine;

// 움직임은 시각 자식에만 적용하므로 전투 거리와 충돌체는 흔들리지 않습니다.
[DisallowMultipleComponent]
public sealed class EnemySpriteAnimator : MonoBehaviour
{
    public enum MonsterKind { Dust, Elite, Boss }
    public const float AttackImpactTime = 0.24f;
    const float AttackDuration = 0.64f;
    const float DeathDuration = 0.72f;
    const float GroundY = -0.5f;
    static readonly string[] Paths = { "dust", "grime", "boss" };
    const float BasicHeight = 0.92f;
    static readonly float[] Heights = { BasicHeight, BasicHeight * 2f, BasicHeight * 3f };
    static Sprite moteSprite;
    SpriteRenderer body;
    SpriteRenderer[] motes;
    MonsterKind kind;
    float baseScale = 1f;
    float footY;
    float clock;
    float attackTime = -1f;
    float hitTime;
    float deathTime;
    float facing = -1f;
    bool dying;
    public bool DeathComplete => dying && (deathTime >= DeathDuration || body == null || body.sprite == null);
    public MonsterKind Kind => kind;

    void Awake()
    {
        var visual = new GameObject("EnemyVisual");
        visual.transform.SetParent(transform, false);
        body = visual.AddComponent<SpriteRenderer>();
        body.sortingOrder = 9;
        foreach (MeshRenderer legacy in GetComponentsInChildren<MeshRenderer>()) legacy.enabled = false;
        clock = Random.value * 6f;
        Configure(MonsterKind.Dust);
    }

    public void Configure(MonsterKind monsterKind)
    {
        kind = monsterKind;
        if (body == null) return;
        body.sprite = Resources.Load<Sprite>("Characters/Monsters/" + Paths[(int)kind]);
        if (body.sprite == null)
        {
            Debug.LogError("Missing monster sprite: " + Paths[(int)kind], this);
            return;
        }
        // Tight 메시의 실제 발끝을 사용해 투명 여백 때문에 공중에 뜨지 않게 합니다.
        footY = float.MaxValue;
        float topY = float.MinValue;
        foreach (Vector2 vertex in body.sprite.vertices)
        {
            footY = Mathf.Min(footY, vertex.y);
            topY = Mathf.Max(topY, vertex.y);
        }
        baseScale = Heights[(int)kind] / Mathf.Max(0.01f, topY - footY);
        Pose(Vector2.one, Vector2.zero, 0f, 1f);
    }

    public void PlayAttack(Vector3 target)
    {
        if (dying) return;
        facing = target.x < transform.position.x ? -1f : 1f;
        body.flipX = facing > 0f;
        attackTime = 0f;
    }

    public void CancelAttack() => attackTime = -1f;
    public void PlayHit() { if (!dying) hitTime = 0.3f; }

    public void PlayDeath()
    {
        if (dying) return;
        dying = true;
        deathTime = 0f;
        attackTime = -1f;
        hitTime = 0f;
        CreateMotes();
    }

    void Update()
    {
        if (body == null || body.sprite == null) return;
        float dt = Time.deltaTime;
        clock += dt;
        if (dying)
        {
            deathTime += dt;
            float t = Mathf.Clamp01(deathTime / DeathDuration);
            float collapse = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.12f) / 0.65f));
            Pose(new Vector2(1f + collapse * 0.65f, 1f - collapse * 0.96f),
                Vector2.zero, Mathf.Sin(t * 32f) * (1f - t) * 5f,
                1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.4f) / 0.6f)));
            body.color = new Color(1f, 1f, 1f, body.color.a);
            for (int i = 0; i < motes.Length; i++)
            {
                float side = (i - 3.5f) / 3.5f;
                motes[i].transform.localPosition = new Vector3(side * t * Heights[(int)kind],
                    GroundY + 0.15f + Mathf.Sin(t * Mathf.PI) * (0.25f + (i % 3) * 0.13f), -0.02f);
                motes[i].transform.localScale = Vector3.one * (0.055f + (i % 3) * 0.02f) * (1f - t);
                Color color = motes[i].color;
                color.a = 1f - t;
                motes[i].color = color;
            }
            return;
        }

        float bob = Mathf.Sin(clock * (kind == MonsterKind.Dust ? 6f : 3.8f));
        Vector2 scale = new Vector2(1f - bob * 0.025f, 1f + bob * 0.035f);
        Vector2 offset = new Vector2(0f, kind == MonsterKind.Dust ? (bob + 1f) * 0.022f : 0f);
        float angle = bob * 1.8f;
        if (attackTime >= 0f)
        {
            attackTime += dt;
            if (attackTime < AttackImpactTime)
            {
                float windup = Mathf.Clamp01(attackTime / (AttackImpactTime * 0.7f));
                float strike = Mathf.Clamp01((attackTime - AttackImpactTime * 0.7f) / (AttackImpactTime * 0.3f));
                scale = Vector2.Lerp(new Vector2(1.12f, 0.86f), new Vector2(1.2f, 0.92f), strike);
                offset.x = facing * Mathf.Lerp(-0.1f * windup, 0.3f, strike);
                angle = facing * Mathf.Lerp(-9f * windup, 12f, strike);
            }
            else
            {
                float recovery = Mathf.SmoothStep(0f, 1f, (attackTime - AttackImpactTime) / (AttackDuration - AttackImpactTime));
                scale = Vector2.Lerp(new Vector2(1.2f, 0.92f), Vector2.one, recovery);
                offset.x = facing * 0.3f * (1f - recovery);
                angle = facing * 12f * (1f - recovery);
                if (attackTime >= AttackDuration) attackTime = -1f;
            }
        }
        hitTime = Mathf.Max(0f, hitTime - dt);
        bool blink = hitTime > 0f && Mathf.FloorToInt(hitTime / 0.05f) % 2 == 1;
        offset.x += hitTime > 0f ? Mathf.Sin(hitTime * 110f) * 0.04f : 0f;
        Pose(scale, offset, angle, blink ? 0.2f : 1f);
    }

    void Pose(Vector2 scale, Vector2 offset, float angle, float alpha)
    {
        if (body.sprite == null) return;
        body.transform.localScale = new Vector3(baseScale * scale.x, baseScale * scale.y, 1f);
        body.transform.localPosition = new Vector3(offset.x,
            GroundY - footY * baseScale * scale.y + offset.y, -0.02f);
        body.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        body.color = new Color(1f, 1f, 1f, alpha);
    }

    void CreateMotes()
    {
        if (moteSprite == null)
        {
            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            moteSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), Vector2.one * 0.5f, 1f);
        }
        motes = new SpriteRenderer[8];
        Color tint = kind == MonsterKind.Dust ? new Color(0.55f, 0.5f, 0.44f) :
            kind == MonsterKind.Elite ? new Color(0.46f, 0.53f, 0.15f) : new Color(0.35f, 0.23f, 0.31f);
        for (int i = 0; i < motes.Length; i++)
        {
            var mote = new GameObject("GrimeFragment");
            mote.transform.SetParent(transform, false);
            motes[i] = mote.AddComponent<SpriteRenderer>();
            motes[i].sprite = moteSprite;
            motes[i].color = tint;
            motes[i].sortingOrder = 11;
            mote.transform.localScale = Vector3.zero;
        }
    }
}
