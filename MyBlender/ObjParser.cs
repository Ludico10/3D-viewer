using MathNet.Numerics.LinearAlgebra;
using System.Globalization;

namespace MyBlender
{
    internal class ObjParser
    {
        public static WireData Parse(string fileName, Color color)
        {
            var wire = new WireData();
            var lines = File.ReadAllLines(fileName);
            var parameters =
                from line in lines
                let split = line.Split(' ')
                select new { name = split.First(), value = split.Skip(1).ToList() };
            foreach (var param in parameters)
            {
                int paramCnt = param.value.Count;
                if (paramCnt > 0 && param.value[0] == "")
                {
                    param.value.RemoveAt(0);
                    paramCnt--;
                }

                if (paramCnt > 0 && param.value[paramCnt-1] == "")
                {
                    param.value.RemoveAt(paramCnt-1);
                    paramCnt--;
                }

                switch (param.name)
                {
                    case "v":
                        if (paramCnt < 5)
                        {
                            var coordinateVector = Vector<double>.Build.DenseOfArray( new[]
                                { double.Parse(param.value[0], CultureInfo.InvariantCulture), 
                                  double.Parse(param.value[1], CultureInfo.InvariantCulture), 
                                  double.Parse(param.value[2], CultureInfo.InvariantCulture), 
                                  1 }
                            );
                            if (paramCnt == 4) coordinateVector[3] = double.Parse(param.value[3]);
                            wire.V.Add(coordinateVector);
                        }
                        else throw new Exception("wrong");
                        break;
                    case "vt":
                        if (paramCnt <= 3)
                        {
                            var vector = Vector<double>.Build.DenseOfArray( 
                                new[] { double.Parse(param.value[0], CultureInfo.InvariantCulture), 0, 0 }
                                );
                            if (paramCnt == 2) 
                                vector[1] = double.Parse(param.value[1], CultureInfo.InvariantCulture);
                            else if (paramCnt == 3) 
                                vector[2] = double.Parse(param.value[2], CultureInfo.InvariantCulture);
                            wire.VT.Add(vector);
                        }
                        else throw new Exception("wrong");
                        break;
                    case "vn":
                        if (paramCnt == 3)
                            wire.VN.Add(Vector<double>.Build.DenseOfArray( new[]
                            { double.Parse(param.value[0], CultureInfo.InvariantCulture),
                              double.Parse(param.value[1], CultureInfo.InvariantCulture),
                              double.Parse(param.value[2], CultureInfo.InvariantCulture), 
                              0
                            }));
                        else throw new Exception("wrong");
                        break;
                    case "f":
                        var vertexList = new List<Vector<double>>();
                        foreach (var strVertex in param.value)
                        {
                            var strCoordinates = strVertex.Split('/');
                            paramCnt = strCoordinates.Length;
                            if (paramCnt <= 3)
                            {
                                var vector = Vector<double>.Build.DenseOfArray( new []
                                { double.Parse(strCoordinates.First(), CultureInfo.InvariantCulture) - 1, 
                                  0, 
                                  double.Parse(strCoordinates.Last(), CultureInfo.InvariantCulture) - 1 
                                });
                                if (vector[0] < 0) vector[0] += wire.V.Count + 1;
                                if (vector[2] < 0) vector[2] += wire.VN.Count + 1;
                                if (strCoordinates[1] != "")
                                {
                                    vector[1] = double.Parse(strCoordinates[1], CultureInfo.InvariantCulture) - 1;
                                    if (vector[1] < 0) vector[1] += wire.VT.Count + 1;
                                }
                                vertexList.Add(vector);
                            }
                            else throw new Exception("wrong");
                        }
                        wire.F.Add(vertexList);
                        break;
                }
            }

            wire.FillColor(color);
            return wire;
        }
    }
}
