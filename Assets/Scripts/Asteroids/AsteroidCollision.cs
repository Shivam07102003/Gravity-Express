using UnityEngine;

public class AsteroidCollision : MonoBehaviour
{
    [Header("Collision Settings")]
    public float knockbackStrength = 5f;
    public float collisionCooldown = 1f;

    private float lastCollisionTime = -100f;

    private void OnCollisionEnter(Collision collision)
    {
        if (Time.time - lastCollisionTime < collisionCooldown)
            return;

        PlayerMovement player =
            collision.collider.GetComponentInParent<PlayerMovement>();

        if (player == null)
            return;

        Vector3 direction =
            player.transform.position -
            transform.position;

        if (direction.sqrMagnitude < 0.001f)
            direction = player.transform.up;

        Vector3 knockbackDirection =
            (direction.normalized +
             player.transform.up * 0.25f).normalized;

        player.ApplyKnockback(
            knockbackDirection * knockbackStrength
        );
        GameAudio.PlayAsteroidHit();

        lastCollisionTime = Time.time;

        Debug.Log("Player hit by asteroid!");
    }
}
