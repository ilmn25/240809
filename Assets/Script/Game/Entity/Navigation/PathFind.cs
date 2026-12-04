using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine; 

public class PathFind 
{
    private const float ObstaclePenalty = 10f; // cost per door/semi cell, so A* prefers paths around them

    public static async Task<List<Node>> FindPath(PathingModule agent, int scanCount)
    {
        await PathScheduler.Acquire(GetPriority(agent));
        try
        { 
            if (!agent.Machine.transform) return null;

            Vector3Int startPosition = NavMap.GetRelativePosition(Vector3Int.FloorToInt(agent.Machine.transform.position));
            Vector3Int endPosition = NavMap.GetRelativePosition(Vector3Int.FloorToInt(agent.GetTargetPosition())); 
            return await Task.Run(() => FindPathAsync(agent, startPosition, endPosition, scanCount));
        }
        finally
        {
            PathScheduler.Release();
        }
    } 

    private static float GetPriority(PathingModule agent)
    {
        MobInfo info = agent.Info;
        float priority = agent.PathingTarget switch
        {
            PathingTarget.Target => 400f,
            PathingTarget.Escape => 320f,
            PathingTarget.Evade => 240f,
            PathingTarget.Strafe => 160f,
            PathingTarget.Home => 120f,
            _ => 0f,
        } + (info is PlayerInfo ? 400f : 0f) + (info.HostileToPlayers ? 120f : 0f) + (info.IsInRenderRange ? 200f : 0f);

        if (Main.PlayerInfo != null)
            priority += Mathf.Max(0f, 1f - Vector3.Distance(Main.PlayerInfo.position, info.position) / Scene.LogicDistance) * 300f;
        if (agent.PathingTarget == PathingTarget.Target && info.Target != null)
            priority += Mathf.Max(0f, 1f - Vector3.Distance(info.position, info.Target.position) / Scene.LogicDistance) * 100f;

        return priority;
    }
 
    private static List<Node> FindPathAsync(PathingModule agent, Vector3Int startPosition, Vector3Int endPosition, int scanCount)
    {  
        List<Node> openList = new List<Node>(); 
        HashSet<Vector3> closedList = new HashSet<Vector3>();
        Vector3 delta;
        float currentDistance;
        float closestDistance = 1000; 
        Vector3Int dirPosition;
        
        float gCost;
        float hCost; 
        bool isFloat;  
         
        
        Node currentNode;
        Node closestNode = null;
        Node neighborNode; 
         
        openList.Add(new Node(startPosition, null, 0, Helper.SquaredDistance(startPosition, endPosition), false, new Vector3Int(0, 0, 0)));
        while (openList.Count > 0 && closedList.Count < scanCount)
        { 
            int bestIndex = 0;
            for (int i = 1; i < openList.Count; i++)
                if (openList[i].F < openList[bestIndex].F) bestIndex = i;
            currentNode = openList[bestIndex];
            openList.RemoveAt(bestIndex);
            closedList.Add(currentNode.Position);
            
            delta = endPosition - currentNode.Position;

            if ((Mathf.Abs(delta.x) <= 1 && delta.y == 0 && delta.z == 0) ||
                (delta.x == 0 && Mathf.Abs(delta.y) <= 1 && delta.z == 0) ||
                (delta.x == 0 && delta.y == 0 && Mathf.Abs(delta.z) <= 1))
            {
                currentNode =  new Node(endPosition, currentNode, 0, 0, false,  Vector3Int.FloorToInt(endPosition - currentNode.Position));
                return currentNode.GetPathList(agent.Info.CanFly);
            }
            
            foreach (var direction in Node.Directions)
            {  
                dirPosition = Vector3Int.FloorToInt(currentNode.Position + direction);
                if (closedList.Contains(dirPosition)) continue;
                 
                isFloat = Node.IsAir(dirPosition + Vector3Int.down); // midair when the cell below is air
                gCost = currentNode.G + Helper.SquaredDistance(currentNode.Position, dirPosition);
                if (direction.x != 0 && direction.z != 0 && isFloat) gCost++;
                if (NavMap.IsSemiBlocking(NavMap.Get(dirPosition))) gCost += ObstaclePenalty;
                  
                bool alreadyOpen = false;
                for (int i = 0; i < openList.Count; i++)
                {
                    if (openList[i].Position == dirPosition && openList[i].G <= gCost) { alreadyOpen = true; break; }
                }
                if (alreadyOpen || !agent.IsValidPosition(dirPosition, direction, currentNode)) continue;   

                hCost = Helper.SquaredDistance(dirPosition, endPosition); 
                neighborNode = new Node(dirPosition, currentNode, gCost, hCost, isFloat, direction);
                openList.Add(neighborNode);

                currentDistance = Helper.SquaredDistance(dirPosition, endPosition);
                if (currentDistance < closestDistance)
                {
                    closestDistance = currentDistance;
                    closestNode = neighborNode;
                }
            }
        }

        return closestNode?.GetPathList(agent.Info.CanFly);
    }
}