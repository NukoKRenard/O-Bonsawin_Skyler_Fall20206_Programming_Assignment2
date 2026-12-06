using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Walking")]
    public float accelerationTime = 1.0f;
    public float decelerationTime = 5.0f;

    [Header("Jumping")]
    public float jumpSpeed;
    public Vector2 gravity; 
    public float coyoteTime = 0.1f;

    [Header("Maximums")]
    public float terminalVelocity = 10;
    public float maxWalkingSpeed = 30.0f;

    //Jump variables
    private float ungroundedTime = 0.0f;
    private bool requestedJump=false;
    private int jumpsLeft = 1;

    //Walking variables
    private Vector2 playerInput;
    
    //General movement objects
    private Rigidbody2D body;

    //Charge variables
    private bool frozenPhysics=false;
    
    public enum FacingDirection {
        left, right
    }

    private FacingDirection direction;

    // Start is called before the first frame update
    void Start()
    {
	   body = GetComponent<Rigidbody2D>();  
           playerInput = Vector2.zero;
    }
   
    // Update is called once per frame
    void Update()
    {
        //The input from the player needs to be determined and then passed in the to the MovementUpdate which should
        //manage the actual movement of the character.
	if (Keyboard.current.dKey.wasPressedThisFrame)
		direction = FacingDirection.right;
	else if (Keyboard.current.aKey.isPressed)
		direction = FacingDirection.left;

	if (IsWalking())
		playerInput = (direction==FacingDirection.right) ? Vector2.right : Vector2.left;
	else
		playerInput = Vector2.zero;

	if (IsGrounded()) ungroundedTime = 0;
	else ungroundedTime += Time.deltaTime;


	if (Keyboard.current.spaceKey.wasPressedThisFrame) requestedJump=true;
    }

    void FixedUpdate()
    {
	    //Resets the number of jumps if the player is grounded.
	    if (IsGrounded()) jumpsLeft = 1;

	    //Horizontal Logic
	    if (IsWalking())
		    body.linearVelocity += new Vector2((maxWalkingSpeed/accelerationTime)*playerInput.x,0)*Time.fixedDeltaTime;
	    else if (IsGrounded())
	    {
		    Vector2 beforeVelocity = body.linearVelocity;
		    Vector2 afterVelocity = body.linearVelocity - new Vector2((maxWalkingSpeed/decelerationTime)*body.linearVelocity.normalized.x,0)*Time.fixedDeltaTime;
		    if (beforeVelocity.x*afterVelocity.x<0)
			    body.linearVelocity = new Vector2(0,body.linearVelocity.y);
		    else
			    body.linearVelocity = afterVelocity;
	    }

	    //Vertical Logic
	    body.linearVelocity+=gravity*Time.fixedDeltaTime;
	    
	    //If the player requested a jump, and is able to jump. 
	    if (requestedJump && ungroundedTime < coyoteTime && jumpsLeft>0)
	    {
		    body.linearVelocity += new Vector2(0,jumpSpeed);
	    }
	    requestedJump = false;

	    //Caps velocity for horizontal and vertical movement.
	    //Horizontal
	    if (Mathf.Abs(body.linearVelocity.x)>maxWalkingSpeed)
		    body.linearVelocity = new Vector2(Mathf.Abs(body.linearVelocity.x)/body.linearVelocity.x*maxWalkingSpeed,body.linearVelocity.y);
	    //Vertical
	    if (Mathf.Abs(body.linearVelocity.y) > terminalVelocity)
		    body.linearVelocity = new Vector2(body.linearVelocity.x,Mathf.Sign(body.linearVelocity.y)*terminalVelocity);
 
    }

    public bool IsWalking()
    {
	    return Keyboard.current.aKey.isPressed || Keyboard.current.dKey.isPressed;
    }
    
    private void MovementUpdate(Vector2 playerInput)
    {
	    this.playerInput = playerInput;
    }

    public bool IsGrounded()
    {
        return Physics2D.Raycast(transform.position,Vector2.down, 0.6f);
    }

    public FacingDirection GetFacingDirection()
    {
        return direction;
    }
}
