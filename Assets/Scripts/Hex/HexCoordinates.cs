// HexCoordinates.cs
using UnityEngine;

[System.Serializable]
public struct HexCoordinates
{
    [SerializeField]
    private int x, z;

    public int X => x;
    public int Z => z;
    public int Y => -X - Z;

    public HexCoordinates(int x, int z)
    {
        this.x = x;
        this.z = z;
    }

    public static HexCoordinates FromOffsetCoordinates(int x, int z)
    {
        return new HexCoordinates(x - z / 2, z);
    }

    public static HexCoordinates FromPosition(Vector3 position)
    {
        float xCoord = position.x / (HexMetrics.innerRadius * 2f);
        float yCoord = -xCoord;
        float offset = position.z / (HexMetrics.outerRadius * 3f);
        xCoord -= offset;
        yCoord -= offset;

        int iX = Mathf.RoundToInt(xCoord);
        int iY = Mathf.RoundToInt(yCoord);
        int iZ = Mathf.RoundToInt(-xCoord - yCoord);

        if (iX + iY + iZ != 0)
        {
            float dX = Mathf.Abs(xCoord - iX);
            float dY = Mathf.Abs(yCoord - iY);
            float dZ = Mathf.Abs(-xCoord - yCoord - iZ);

            if (dX > dY && dX > dZ)
            {
                iX = -iY - iZ;
            }
            else if (dZ > dY)
            {
                iZ = -iX - iY;
            }
        }

        return new HexCoordinates(iX, iZ);
    }

    public override string ToString()
    {
        return "(" + X + ", " + Y + ", " + Z + ")";
    }

    public string ToStringOnSeparateLines()
    {
        return X + "\n" + Y + "\n" + Z;
    }

    public HexCoordinates[] GetNeighbors()
    {
        return new HexCoordinates[]
        {
            new HexCoordinates(X + 1, Z - 1),
            new HexCoordinates(X + 1, Z),
            new HexCoordinates(X, Z + 1),
            new HexCoordinates(X - 1, Z + 1),
            new HexCoordinates(X - 1, Z),
            new HexCoordinates(X, Z - 1)
        };
    }
}