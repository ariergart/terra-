using Mirror;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class nagart : NetworkBehaviour
{

    [SerializeField] private float speed = 7f;

    [SerializeField] private Transform taz;
    [SerializeField] private Rigidbody2D rb;

    [SerializeField] private GameObject GroundCheck;
    int i;
    void Awake()
    {
         i = 5;
    }

    void Update()
    {

        print(i);


    }
  
}