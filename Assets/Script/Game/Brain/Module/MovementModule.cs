using System;
using UnityEngine;

[Serializable]
public abstract class MovementModule : DynamicModule
{
    private const float SlideDegree = 0.3f;
    
    protected float DeltaTime;  
    protected Vector3 NewPosition;
    protected Vector3 WindStep => Wind.PushVelocity * DeltaTime;
    
    private float _testPosition;
    private Vector3 _testPositionA;
    private Vector3 _testPositionB;
    private Vector3 _tempPosition;
 
    protected void HandleObstacle(Vector3 position)
    {
        Vector3 current = Machine.transform.position;
        NewPosition = current;
        bool alongX = Info.Direction.x != 0;
        //! slide along the free axis when hitting a wall diagonally
        if (alongX && IsMovable(new Vector3(position.x, current.y, current.z)))
        {
            NewPosition = new Vector3(position.x, current.y, current.z);
            return;
        }
        if (Info.Direction.z != 0 && IsMovable(new Vector3(current.x, current.y, position.z)))
        {
            NewPosition = new Vector3(current.x, current.y, position.z);
            return;
        }

        //! slide against the wall, testing both sideways offsets
        float step = Info.SpeedCurrent * DeltaTime;
        _testPosition = alongX
            ? current.x + SlideDegree * Info.Direction.x * step
            : current.z + SlideDegree * Info.Direction.z * step;
        _testPositionA = alongX ? new Vector3(_testPosition, current.y, current.z) : new Vector3(current.x, current.y, _testPosition);
        _testPositionB = _testPositionA;
        if (alongX)
        {
            _testPositionA.z -= step;
            _testPositionB.z += step;
        }
        else
        {
            _testPositionA.x -= step;
            _testPositionB.x += step;
        }
        bool movableA = IsMovable(_testPositionA);
        if (movableA != IsMovable(_testPositionB))
            NewPosition = movableA ? _testPositionA : _testPositionB;
    }
    
    protected void HandleMove()
    { 
        if (Main.CreativeMode && Info != Main.PlayerInfo) NewPosition = Machine.transform.position;
        
        if ((Info.Gravity < 0f && Info.Velocity.y > Info.Gravity) ||
            (Info.Gravity > 0f && Info.Velocity.y < Info.Gravity)) //terminal velocity
        {
            Info.Velocity.y += Info.Gravity * DeltaTime;
        } 
        
        _tempPosition = new Vector3(NewPosition.x + Info.Velocity.x * DeltaTime, NewPosition.y, NewPosition.z);
        if (!IsMovable(_tempPosition))
            Info.Velocity.x = 0; 
        else
            NewPosition = _tempPosition;
        
        _tempPosition = new Vector3(NewPosition.x, NewPosition.y, NewPosition.z + Info.Velocity.z * DeltaTime);
        if (!IsMovable(_tempPosition))
            Info.Velocity.z = 0; 
        else
            NewPosition = _tempPosition;
        
        Info.Velocity.x = Mathf.MoveTowards(Info.Velocity.x, 0f, 30 * Time.deltaTime);
        Info.Velocity.z = Mathf.MoveTowards(Info.Velocity.z, 0f, 30 * Time.deltaTime);
        
        _tempPosition = new Vector3(NewPosition.x, NewPosition.y + Info.Velocity.y * DeltaTime, NewPosition.z);
        if (!IsMovable(_tempPosition))
        { 
            if (Info.Velocity.y < 0) Info.IsGrounded = true;
            Info.Velocity.y = 0;
            Machine.transform.position = NewPosition;
        } 
        else
        {
            Machine.transform.position = _tempPosition;
        } 
        
        
    }
    
    protected bool IsMovable(Vector3 newPosition) => !NavMap.IsBlocked(newPosition); 
}