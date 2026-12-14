using UnityEngine;

public class SlimeMovementModule : GroundMovementModule
{
    private int _timer;
    private int _jumpDelay = -1;

    protected override void HandleJump()
    {
        if (Info.IsGrounded) Info.SpeedCurrent = 0;

        if (!Info.IsGrounded || Info.Direction == Vector3.zero) return;
        if (_jumpDelay < 0) _jumpDelay = Random.Range(20, 71);
        _timer++;
        if (_timer > _jumpDelay)
        {
            _timer = 0;
            _jumpDelay = Random.Range(20, 71);
            Info.Velocity.y = Info.JumpVelocity;
            Info.IsGrounded = false;
        }
    }
}