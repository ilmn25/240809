public class GenTaskShip : IGenTask
{
    public void RunWorld(World world) => Ship.Build(world);
}
