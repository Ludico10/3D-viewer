using MathNet.Numerics.LinearAlgebra;

namespace MyBlender
{
    public partial class Form1 : Form
    {
        private const string path = "your path.obj";

        private double k_back = 0.1;
        private double k_ambient = 0.9;
        private double k_mirror = 0.0;
        private double k_shine = 0.0;

        private Color back_color = Color.Gray;
        private Color amb_color = Color.Gray;      //используется и для Ламберта
        private Color mirror_color = Color.Gray;

        private double[] light_pos = new[] { 0.0, 30.0, 0.0, 1.0 };

        private double R = 25;
        private double Phi = Math.PI / 180 * 0;        //vertical
        private double Alpha = Math.PI / 180 * 0;     //horisontal

        private double near = 10;
        private double far = 50;

        private readonly WireData data;
        private Drawer3D drawer;

        private Matrix<double> viewMatrix;
        private Matrix<double> projectionMatrix;
        private Matrix<double> viewportMatrix;
        private Vector<double> eye;
        private FongLightning lightning;

        public Form1()
        {
            InitializeComponent();
            data = ObjParser.Parse(path, amb_color);
            drawer = new Drawer3D(pictureBox1);
            eye = WireData.CreateEye(R, Phi, Alpha);
            viewMatrix = WireData.CreateView(eye, Vector<double>.Build.Dense(3));
            projectionMatrix = WireData.CreateProjection(Math.PI / 2, (double)pictureBox1.Width / pictureBox1.Height, near, far);
            viewportMatrix = WireData.CreateViewport(pictureBox1.Width, pictureBox1.Height, 0, 0);
            lightning = new FongLightning(light_pos, k_back, k_ambient, k_mirror, k_shine, back_color, amb_color, mirror_color);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            var bufferData = new WireData(data);
            for (int i = 0; i < bufferData.V.Count; i++)
            {
                bufferData.V[i] = VectorTransformation(bufferData.V[i]);
            }

            for (int i = 0; i < bufferData.VN.Count; i++)
            {
                bufferData.VN[i] = VectorTransformation(bufferData.VN[i]);
            }

            //lightning.position = VectorTransformation(lightning.position);
            //lightning.position = projectionMatrix.Multiply(lightning.position);
            //lightning.position = viewportMatrix.Multiply(lightning.position);
            pictureBox1.Image = drawer.DDAWire(bufferData, data, lightning, eye);
        }

        private Vector<double> VectorTransformation(Vector<double> vector)
        {
            vector = viewMatrix.Multiply(vector);
            //vector = VectorOperations.LocalMove(vector, Vector<double>.Build.DenseOfArray(new[] { 0.0, 0, pictureBox1.Height / 2*Math.Cos(Phi), 0 }));
            vector = projectionMatrix.Multiply(vector);
            var temp = vector[3];
            if (temp != 0)
            {
                vector /= temp;
            }
            vector = viewportMatrix.Multiply(vector);
            if (temp != 0)
            {
                vector[3] = 1 / temp;
            }
            return vector;
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            const double delta = 0.1;

            switch (e.KeyCode)
            {
                case Keys.A:
                    Alpha -= delta;
                    eye = WireData.CreateEye(R, Alpha, Phi);
                    viewMatrix = WireData.CreateView(eye, Vector<double>.Build.Dense(3));
                    break;
                case Keys.D:
                    Alpha += delta;
                    eye = WireData.CreateEye(R, Alpha, Phi);
                    viewMatrix = WireData.CreateView(eye, Vector<double>.Build.Dense(3));
                    break;
                case Keys.S:
                    Phi -= delta;
                    Phi = Math.Clamp(Phi, -Math.PI / 2, Math.PI / 2);
                    eye = WireData.CreateEye(R, Alpha, Phi);
                    viewMatrix = WireData.CreateView(eye, Vector<double>.Build.Dense(3));
                    break;
                case Keys.W:
                    Phi += delta;
                    Phi = Math.Clamp(Phi, -Math.PI / 2, Math.PI / 2);
                    eye = WireData.CreateEye(R, Alpha, Phi);
                    viewMatrix = WireData.CreateView(eye, Vector<double>.Build.Dense(3));
                    break;
                case Keys.Q:
                    R += delta * 10;
                    eye = WireData.CreateEye(R, Alpha, Phi);
                    viewMatrix = WireData.CreateView(eye, Vector<double>.Build.Dense(3));
                    break;
                case Keys.E:
                    R -= delta * 10;
                    eye = WireData.CreateEye(R, Alpha, Phi);
                    viewMatrix = WireData.CreateView(eye, Vector<double>.Build.Dense(3));
                    break;
                case Keys.Z:
                    foreach (var v in data.V)
                        VectorOperations.LocalScale(v, Vector<double>.Build.Dense(3, delta + 1));
                    foreach (var vn in data.VN)
                        VectorOperations.LocalScale(vn, Vector<double>.Build.Dense(3, delta + 1));
                    break;
                case Keys.X:
                    foreach (var v in data.V)
                        VectorOperations.LocalScale(v, Vector<double>.Build.Dense(3, 1 - delta));
                    foreach (var vn in data.VN)
                        VectorOperations.LocalScale(vn, Vector<double>.Build.Dense(3, 1 - delta));
                    break;
                case Keys.R:
                    foreach (var v in data.V)
                        VectorOperations.LocalMove(v, Vector<double>.Build.Dense(3, -delta));
                    foreach (var vn in data.VN)
                        VectorOperations.LocalMove(vn, Vector<double>.Build.Dense(3, -delta));
                    break;
                case Keys.T:
                    foreach (var v in data.V)
                        VectorOperations.LocalMove(v, Vector<double>.Build.Dense(3, delta));
                    foreach (var vn in data.VN)
                        VectorOperations.LocalMove(vn, Vector<double>.Build.Dense(3, delta));
                    break;
                case Keys.O:
                    foreach (var v in data.V)
                        VectorOperations.LocalRotateZ(v, -delta);
                    foreach (var vn in data.VN)
                        VectorOperations.LocalRotateZ(vn, -delta);
                    break;
                case Keys.P:
                    foreach (var v in data.V)
                        VectorOperations.LocalRotateZ(v, delta);
                    foreach (var vn in data.VN)
                        VectorOperations.LocalRotateZ(vn, delta);
                    break;
                case Keys.I:
                    foreach (var v in data.V)
                        VectorOperations.LocalRotateY(v, delta);
                    foreach (var vn in data.VN)
                        VectorOperations.LocalRotateY(vn, delta);
                    break;
                case Keys.K:
                    foreach (var v in data.V)
                        VectorOperations.LocalRotateY(v, -delta);
                    foreach (var vn in data.VN)
                        VectorOperations.LocalRotateY(vn, -delta);
                    break;
                case Keys.J:
                    foreach (var v in data.V)
                        VectorOperations.LocalRotateX(v, -delta);
                    foreach (var vn in data.VN)
                        VectorOperations.LocalRotateX(vn, -delta);
                    break;
                case Keys.L:
                    foreach (var v in data.V)
                        VectorOperations.LocalRotateX(v, delta);
                    foreach (var vn in data.VN)
                        VectorOperations.LocalRotateX(vn, delta);
                    break;
            }

            Form1_Load(sender, e);
        }

        private void Form1_Resize(object sender, EventArgs e)
        {
            pictureBox1.Location = new Point(0, 0);
            pictureBox1.Size = new Size(Width, Height);
            drawer = new Drawer3D(pictureBox1);
            projectionMatrix = WireData.CreateProjection(Math.PI / 2, (double)pictureBox1.Width / pictureBox1.Height, 10, 50);
            viewportMatrix = WireData.CreateViewport(pictureBox1.Width, pictureBox1.Height, 0, 0);
            Form1_Load(sender, e);
        }
    }
}