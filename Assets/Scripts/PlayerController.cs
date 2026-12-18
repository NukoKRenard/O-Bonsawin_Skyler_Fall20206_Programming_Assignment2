using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    //Variables for each component. (Broken up by component.)
    [Header("Walking")]
    public float accelerationTime = 1.0f;
    public float decelerationTime = 5.0f;
    public float maxWalkingSpeed = 30.0f;
    
    private Vector2 playerInput;
    

    [Header("Jumping")]
    public float apexHeight = 10.0f;
    public float apexTime = 2.0f;
    public int jumpsAllowed = 1;
    public float coyoteTime = 0.1f;
    public float terminalVelocity = 10; 
    //If this number gets too small, then floating point errors make it so the player is never grounded.
    public float groundedCheckDistance = 0.025f;
    private float ungroundedTime = 0.0f;
    private bool requestedJump=false;
    private int jumpsLeft = 1;
    private bool usedGroundJump=false;

   
    [Header("Charge")]
    public float chargeMultiplier = 2.0f;
    public float chargeTime = 1.0f;
    public float chargeCooldown = 3.0f;
  
    private PhysicsState frozenPhysicsState=PhysicsState.unfrozen;
    private float chargePercent=0;
    private float chargeCooldownTime=0;
    private Vector2 velocityBeforeCharge;

    [Header("Knockback")]
    public float knockbackForceMultiplier = 2.0f;
    public float knockbackDischargeTime = 1.0f;
   
    private float knockbackDischargeTimer = 0.0f;

    //General movement objects
    private Rigidbody2D body;
    private BoxCollider2D collider;

    //This enum is used to schedule a charge. I could have used a coroutine here, however I wanted to use an enum so I could practice something new.
    private enum PhysicsState {
	    unfrozen, beginning, charging, awaiting_release
    }

      public enum FacingDirection {
        left, right
    }


    private FacingDirection direction;

    // Start is called before the first frame update
    void Start()
    {
	   body = GetComponent<Rigidbody2D>();
           collider = GetComponent<BoxCollider2D>();
	   playerInput = Vector2.zero;
    }
   
    // Update is called once per frame
    void Update()
    {
	//Walking controlls
	if (Keyboard.current.dKey.wasPressedThisFrame)
		direction = FacingDirection.right;
	else if (Keyboard.current.aKey.isPressed)
		direction = FacingDirection.left;

	//Changes the direction that the player is facing.
	if (IsWalking())
		playerInput = (direction==FacingDirection.right) ? Vector2.right : Vector2.left;
	else
		playerInput = Vector2.zero;

	//Reset coyotetime.
	if (IsGrounded()) ungroundedTime = 0;
	else ungroundedTime += Time.deltaTime;

	//Jumping controlls.
	if (Keyboard.current.spaceKey.wasPressedThisFrame) requestedJump=true;

	//Charging controlls.
	if (Keyboard.current.cKey.wasPressedThisFrame && chargeCooldownTime <= 0)
	{
		chargePercent=0;
		frozenPhysicsState = PhysicsState.beginning; 
	}

	//If the player stops the charge, we want to make it so that the cooldown resets, but if they are not charging we don't want to reset the cooldown.
	if (Keyboard.current.cKey.wasReleasedThisFrame && !(chargeCooldownTime>0)) chargeCooldownTime = chargeCooldown;
	if (Keyboard.current.cKey.isPressed && chargeCooldownTime <= 0)
	{
		//Add to the charge while the player holds the C key.
		chargePercent += Time.deltaTime/chargeTime;
	        if (chargePercent >= 1)
		{
			chargePercent=1;
			chargeCooldownTime=chargeCooldown;
		}	
	}
	//Reduce the cooldown while the charge is inactive.
	if (frozenPhysicsState == PhysicsState.unfrozen)
	{
		chargeCooldownTime-=Time.deltaTime;
	}
	if (((!Keyboard.current.cKey.isPressed) || chargePercent>.99f) && frozenPhysicsState == PhysicsState.charging) frozenPhysicsState = PhysicsState.awaiting_release;
    }

    //The effect of this function is subtle. Its a small change but it makes the charge feel more powerfull.
    //Try settinng the multiplier to zero, and you will see how this function changes the physics interaction.
    public void OnCollisionEnter2D(Collision2D other)
    {
	   if (other.gameObject.CompareTag("Terrain"))
		   knockbackDischargeTimer+=knockbackDischargeTime;
	   
	   //If the player is being flung from a charge, and that charge hasn't dissipated yet.
	   if (knockbackDischargeTimer<knockbackDischargeTime)
	   {
		   //Right now this code only accelerates the object, however you could also use it to apply damage to an enemy if you wanted. (I didn't do that since it's not physics related)
		   
		   other.rigidbody.AddForce(body.linearVelocity*knockbackForceMultiplier);
	   } 
    }

    void FixedUpdate()
    {
	    //These are calculated every frame, so that they can be changed on the fly by a designer.
	    float jumpSpeed = 2*apexHeight/apexTime;
	    Vector2 gravity = new Vector2(0,-2*apexHeight/(apexTime*apexTime)); 
	    
	    //This massive switch statement is in charge of scheduling everything that should happen in the charge.
	    switch (frozenPhysicsState) {
		    //When the player first presses down the C key to charge.
		    case PhysicsState.beginning:
			    velocityBeforeCharge=body.linearVelocity;
			    body.linearVelocity = Vector2.zero;
			    frozenPhysicsState = PhysicsState.charging;			    
			    break;

		    //While the player is holding down the C key and is continuing to charge.
		    case PhysicsState.charging:
			    body.linearVelocity = Vector2.zero;
			    break;

		    //When the charge is fully charged, OR the player lets go of the C key.
		    case PhysicsState.awaiting_release:
			    body.linearVelocity = velocityBeforeCharge*chargePercent*chargeMultiplier;
			    knockbackDischargeTimer=0;
			    chargePercent=0;
			    frozenPhysicsState = PhysicsState.unfrozen;
			    break;

		    //Default movement behavoir. (Before and After a charge)
		    default:
			    //Resets the number of jumps if the player is grounded.
			    if (IsGrounded()) jumpsLeft = jumpsAllowed;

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
			    if (requestedJump && jumpsLeft > 0)
			    {
				    if (ungroundedTime < coyoteTime && !usedGroundJump)
				    {
					    StartCoroutine(CancelCoyote());
					    usedGroundJump = true;
					    EnactJump(jumpSpeed);
				    }
				    //We subtract one here, because the first jump will always be on the ground.
				    else if (jumpsLeft-1>0)
				    {
					    jumpsLeft -=1;
					    EnactJump(jumpSpeed);
				    }
			    }
			    requestedJump = false;

			    //Caps velocity for horizontal and vertical movement.
			    //Horizontal
			    if (Mathf.Abs(body.linearVelocity.x)>maxWalkingSpeed)
				    body.linearVelocity = new Vector2(Mathf.Abs(body.linearVelocity.x)/body.linearVelocity.x*maxWalkingSpeed,body.linearVelocity.y);
			    //Vertical
			    if (Mathf.Abs(body.linearVelocity.y) > terminalVelocity)
				    body.linearVelocity = new Vector2(body.linearVelocity.x,Mathf.Sign(body.linearVelocity.y)*terminalVelocity);

			    knockbackDischargeTimer+=Time.fixedDeltaTime;
			    break;
	    }
    }

    IEnumerator CancelCoyote()
    {
	    //Waits for the player to become ungrounded.
	    yield return new WaitForSeconds(0.1f); 
	    ungroundedTime+=coyoteTime;
	    usedGroundJump=false;
    }

    //This is put into a function, as it is called for both normal jumps and midair jumps.
    private void EnactJump(float jumpSpeed)
    {
	    body.linearVelocity = new Vector2(body.linearVelocity.x,jumpSpeed);
    }

    public bool IsWalking()
    {
	    return Keyboard.current.aKey.isPressed || Keyboard.current.dKey.isPressed; //I could change this to "(Keyboard.current.aKey.isPressed || Keyboard.current.dKey.isPressed) && !IsGrounded()" but I think it's funny when the charachter is walking in midair.
    }

    public bool IsGrounded()
    {
	//We calculate the bounds of the player, and then use that to make one raycast on each side that detects if the player is grounded.
        Bounds bounds = collider.bounds;

	Vector2 bottomLeft = new Vector2(bounds.min.x,bounds.min.y);
	Vector2 bottomRight = new Vector2(bounds.max.x,bounds.min.y);

	
        return (bool)Physics2D.Raycast(bottomLeft,Vector2.down, groundedCheckDistance) || (bool)Physics2D.Raycast(bottomRight,Vector2.down, groundedCheckDistance);
    }

    public FacingDirection GetFacingDirection()
    {
        return direction;
    }
}
