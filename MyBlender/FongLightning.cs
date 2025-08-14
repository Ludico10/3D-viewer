using MathNet.Numerics.LinearAlgebra;

namespace MyBlender
{
    public struct LightPart
    {
        public double k;
        public Color color;
    }

    internal class FongLightning
    {
        public Vector<double> position;

        private LightPart[] light;
        private double k_shine;

        public FongLightning(double[] pos, double bk, double ak, double mk, double shk, Color bc, Color ac, Color mc)
        {
            position = Vector<double>.Build.DenseOfArray(pos);
            light = new LightPart[3]
            {
                new LightPart(){ k = bk, color = bc },
                new LightPart(){ k = ak, color = ac },
                new LightPart(){ k = mk, color = mc }
            };
            k_shine = shk;
        }

        public FongLightning(FongLightning lightning)
        {
            light = lightning.light;
            k_shine = lightning.k_shine;
            position = lightning.position;
        }

        public FongLightning(Vector<double> pos, double bk, double ak, double mk, double shk, Color bc, Color ac, Color mc)
        {
            position = pos;
            light = new LightPart[3]
            {
                new LightPart(){ k = bk, color = bc },
                new LightPart(){ k = ak, color = ac },
                new LightPart(){ k = mk, color = mc }
            };
            k_shine = shk;
        }

        public void ChangeColors(Color backColor, Color ambColor, Color mirColor)
        {
            light[0].color = backColor;
            light[1].color = ambColor;
            light[2].color = mirColor;
        }

        public Color GetPixelColor(Vector<double> normal, Vector<double> pixel)
        {
            var backColor = GetBackgroundColor(light[0], light[0].color);
            var pixelLight = VectorOperations.VectorNormalize(pixel - position);
            normal = VectorOperations.VectorNormalize(normal);
            var ambientColor = GetAmbientColor(light[1], light[1].color, pixelLight, normal);
            var mirrorColor = GetMirrorColor(light[2], light[2].color, pixelLight, normal, -pixel);
            var resultColor = new double[3];
            for (int i = 0; i < resultColor.Length; i++)
            {
                resultColor[i] = (backColor[i]);
                resultColor[i] = Math.Max(resultColor[i], 0);
            }

            return Color.FromArgb((int)resultColor[0], (int)resultColor[1], (int)resultColor[2]);
        }

        public Color GetPixelColor(Vector<double> normal, Vector<double> pixel, Color bc, Color ac, Color mc)
        {
            var backColor = GetBackgroundColor(light[0], bc);
            var pixelLight = VectorOperations.VectorNormalize(pixel - position);
            normal = VectorOperations.VectorNormalize(normal);
            var ambientColor = GetAmbientColor(light[1], ac, pixelLight, normal);
            var mirrorColor = GetMirrorColor(light[2], mc, pixelLight, normal, -pixel);
            var resultColor = new double[3];
            for (int i = 0; i < resultColor.Length; i++)
            {
                resultColor[i] = Math.Min(backColor[i] + ambientColor[i] + mirrorColor[i], 255);
                resultColor[i] = Math.Max(resultColor[i], 0);
            }

            return Color.FromArgb((int)resultColor[0], (int)resultColor[1], (int)resultColor[2]);
        }

        public Color GetDifColor(Color dif)
        {
            var color = GetBackgroundColor(light[0], dif);
            return Color.FromArgb((int)color[0], (int)color[1], (int)color[2]);
        }

        private double[] GetBackgroundColor(LightPart light, Color color)
        { 
            return new double[] { color.R * light.k, color.G * light.k, color.B * light.k };
        }

        private double[] GetAmbientColor(LightPart light, Color color, Vector<double> pixelLight, Vector<double> normal)
        {
            var val = Math.Max(VectorOperations.VectorNormalize(normal) * VectorOperations.VectorNormalize(pixelLight), 0);
            return new double[] { color.R * val * light.k, color.G * val * light.k, color.B * val * light.k };
        }

        private double[] GetMirrorColor(LightPart light, Color color, Vector<double> pixelLight, Vector<double> normal, Vector<double> eye)
        {
            var r = pixelLight - 2 * (pixelLight * normal) * normal;
            var val = VectorOperations.VectorNormalize(r) * VectorOperations.VectorNormalize(eye);
            val = Math.Pow(Math.Max(val, 0), k_shine);
            return new double[] { color.R * val * light.k, color.G * val * light.k, color.B * val * light.k };
        }
    }
}
