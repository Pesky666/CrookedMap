using UnityEngine;

public class NPC_anim : MonoBehaviour
{
    SpriteRenderer spriteRenderer;

    public Sprite animA;
    public Sprite animB;

    float timer;
    int flipFlop;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.sprite = animA;
    }

    void Update()
    {
        // flipflop sprite every 1 sec
        timer += Time.deltaTime;

        if (timer > 1)
        {
            timer = 0;
            flipFlop++;

            if (flipFlop % 2 == 1) spriteRenderer.sprite = animA;
            else spriteRenderer.sprite = animB;
        }
    }
}
