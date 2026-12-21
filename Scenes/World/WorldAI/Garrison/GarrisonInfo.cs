using Godot.Collections;

namespace DuchyOfThorns;

[GlobalClass]
public partial class GarrisonInfo : Resource
{
    [Export] public Array<UnitInfo> UnitQueue { get; private set; }
    [Export] public Array<Vector2> UnitOrigins { get; private set; }

    
    public GarrisonInfo()
    {
        UnitQueue = [];
        UnitOrigins = [];
    }
}
