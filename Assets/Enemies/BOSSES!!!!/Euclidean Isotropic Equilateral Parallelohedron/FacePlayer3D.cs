using UnityEngine;

public class FacePlayer3D : MonoBehaviour
{
    private Transform player;

    void Start()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }
    }

    void Update()
    {
        if (player != null)
        {
            // Forces the object's forward vector (Z-axis) to point directly at the player
            transform.LookAt(player);
        }
    }
}