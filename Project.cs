using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Windows_Engine
{
    public class Game : GameWindow
    {
        private int shaderProgram;
        private int vaoCube;
        private int texCube;
        private Camera camera = new();
        private Matrix4 projection;
        private float fov = 60f;

        private List<GameObject3D> bricks = new();
        private GameObject3D paddle;
        private Ball3D ball;

        private int uModel, uView, uProj, uViewPos, uLightPos, uLightColor, uLightIntensity;
        private int uMatAmbient, uMatDiffuse, uMatSpecular, uMatShininess;
        private int uTexture;

        public Game(GameWindowSettings gws, NativeWindowSettings nws) : base(gws, nws)
        {
            CursorState = CursorState.Grabbed;
        }

        protected override void OnLoad()
        {
            base.OnLoad();

            // Set background and enable depth test
            GL.ClearColor(0.1f, 0.12f, 0.15f, 1f);
            GL.Enable(EnableCap.DepthTest);

            // Compile shaders (you can reuse your embedded shader code)
            shaderProgram = ShaderHelper.CompileDefaultShader();
            GL.UseProgram(shaderProgram);

            // Get uniform locations
            uModel = GL.GetUniformLocation(shaderProgram, "model");
            uView = GL.GetUniformLocation(shaderProgram, "view");
            uProj = GL.GetUniformLocation(shaderProgram, "projection");
            uViewPos = GL.GetUniformLocation(shaderProgram, "viewPos");
            uLightPos = GL.GetUniformLocation(shaderProgram, "lightPos");
            uLightColor = GL.GetUniformLocation(shaderProgram, "lightColor");
            uLightIntensity = GL.GetUniformLocation(shaderProgram, "lightIntensity");
            uMatAmbient = GL.GetUniformLocation(shaderProgram, "matAmbient");
            uMatDiffuse = GL.GetUniformLocation(shaderProgram, "matDiffuse");
            uMatSpecular = GL.GetUniformLocation(shaderProgram, "matSpecular");
            uMatShininess = GL.GetUniformLocation(shaderProgram, "matShininess");
            uTexture = GL.GetUniformLocation(shaderProgram, "uTexture");

            // Create cube mesh VAO
            vaoCube = MeshHelper.CreateCubeMesh();

            // Create dummy white texture
            texCube = TextureHelper.CreateWhiteTexture();

            // Initialize game objects
            InitializeGameObjects();

            // Setup projection
            projection = Matrix4.CreatePerspectiveFieldOfView(MathHelper.DegreesToRadians(fov), Size.X / (float)Size.Y, 0.1f, 100f);
        }

        private void InitializeGameObjects()
        {
            // Paddle at bottom center
            paddle = new GameObject3D
            {
                Position = new Vector3(0, -1f, 0),
                Size = new Vector3(3f, 0.5f, 1f),
                Color = new Vector3(1f, 0f, 1f)
            };

            // Ball starting above paddle
            ball = new Ball3D
            {
                Position = new Vector3(0, -0.5f, 0),
                Radius = 0.3f,
                Velocity = new Vector3(1f, 1f, 0),
                Color = new Vector3(1f, 1f, 0f)
            };

            // Create bricks in a grid
            bricks.Clear();
            int rows = 3, cols = 7;
            float spacing = 4f;
            Vector3 start = new Vector3(-spacing * (cols - 1) / 2f, 2f, 0);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    bricks.Add(new GameObject3D
                    {
                        Position = start + new Vector3(c * spacing, r, 0),
                        Size = new Vector3(3f, 1f, 1f),
                        Color = new Vector3(1f, 0f, 0f),
                        Destroyed = false
                    });
                }
            }
        }

        protected override void OnUpdateFrame(FrameEventArgs args)
        {
            base.OnUpdateFrame(args);
            float dt = (float)args.Time;

            var kb = KeyboardState;

            if (kb.IsKeyDown(Keys.Escape))
                Close();

            // Simple paddle movement left/right
            float paddleSpeed = 5f;
            if (kb.IsKeyDown(Keys.A))
                paddle.Position += new Vector3(-paddleSpeed * dt, 0, 0);
            if (kb.IsKeyDown(Keys.D))
                paddle.Position += new Vector3(paddleSpeed * dt, 0, 0);

            // Clamp paddle X position
            paddle.Position = new Vector3(MathHelper.Clamp(paddle.Position.X, -8f, 8f), paddle.Position.Y, paddle.Position.Z);

            // Move ball
            ball.Move(dt);

            // Ball-wall collisions (left/right and top)
            if (ball.Position.X - ball.Radius < -10f || ball.Position.X + ball.Radius > 10f)
                ball.Velocity = new Vector3(-ball.Velocity.X, ball.Velocity.Y, ball.Velocity.Z);

            if (ball.Position.Y + ball.Radius > 6f)
                ball.Velocity = new Vector3(ball.Velocity.X, -ball.Velocity.Y, ball.Velocity.Z);

            // Ball-paddle collision
            if (CollisionHelper.SphereAABBCollision(ball.Position, ball.Radius, paddle.Position - paddle.Size / 2, paddle.Position + paddle.Size / 2))
            {
                ball.Velocity = new Vector3(ball.Velocity.X, Math.Abs(ball.Velocity.Y), ball.Velocity.Z);
            }

            // Ball-bricks collision
            foreach (var brick in bricks.Where(b => !b.Destroyed))
            {
                if (CollisionHelper.SphereAABBCollision(ball.Position, ball.Radius, brick.Position - brick.Size / 2, brick.Position + brick.Size / 2))
                {
                    brick.Destroyed = true;
                    ball.Velocity = new Vector3(ball.Velocity.X, -ball.Velocity.Y, ball.Velocity.Z);
                    break;
                }
            }

            // Ball fell down below paddle resets position
            if (ball.Position.Y - ball.Radius < -5f)
            {
                ball.Position = new Vector3(0, -0.5f, 0);
                ball.Velocity = new Vector3(1f, 1f, 0);
            }

            // Update camera controls as needed (optional)
        }

        protected override void OnRenderFrame(FrameEventArgs args)
        {
            base.OnRenderFrame(args);
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            GL.UseProgram(shaderProgram);

            // Set camera uniforms
            Matrix4 view = camera.GetViewMatrix();
            GL.UniformMatrix4(uView, false, ref view);
            GL.UniformMatrix4(uProj, false, ref projection);
            GL.Uniform3(uViewPos, camera.Position);
            GL.Uniform3(uLightPos, new Vector3(0f, 4f, 4f));
            GL.Uniform3(uLightColor, Vector3.One);
            GL.Uniform1(uLightIntensity, 2f);
            GL.Uniform3(uMatAmbient, new Vector3(0.2f));
            GL.Uniform3(uMatDiffuse, new Vector3(0.8f));
            GL.Uniform3(uMatSpecular, new Vector3(0.8f));
            GL.Uniform1(uMatShininess, 64f);

            GL.BindVertexArray(vaoCube);
            GL.ActiveTexture(TextureUnit.Texture0);
            GL.BindTexture(TextureTarget.Texture2D, texCube);
            GL.Uniform1(uTexture, 0);

            // Draw paddle
            DrawGameObject(paddle);

            // Draw bricks
            foreach (var brick in bricks.Where(b => !b.Destroyed))
            {
                DrawGameObject(brick);
            }

            // Draw ball as scaled cube surrogate
            DrawBall(ball);

            SwapBuffers();
        }

        private void DrawGameObject(GameObject3D obj)
        {
            Matrix4 model = Matrix4.CreateScale(obj.Size) * Matrix4.CreateTranslation(obj.Position);
            GL.UniformMatrix4(uModel, false, ref model);
            // You can pass object color if shader supports it or set material color
            GL.DrawArrays(PrimitiveType.Triangles, 0, 36);
        }

        private void DrawBall(Ball3D ball)
        {
            Matrix4 model = Matrix4.CreateScale(ball.Radius * 2f) * Matrix4.CreateTranslation(ball.Position);
            GL.UniformMatrix4(uModel, false, ref model);
            GL.DrawArrays(PrimitiveType.Triangles, 0, 36);
        }

        protected override void OnResize(ResizeEventArgs e)
        {
            base.OnResize(e);
            GL.Viewport(0, 0, e.Width, e.Height);
            projection = Matrix4.CreatePerspectiveFieldOfView(MathHelper.DegreesToRadians(fov), (float)e.Width / e.Height, 0.1f, 100f);
        }

        protected override void OnUnload()
        {
            GL.DeleteProgram(shaderProgram);
            GL.DeleteVertexArray(vaoCube);
            GL.DeleteTexture(texCube);
            base.OnUnload();
        }
    }

    // Helper classes to organize game objects
    public class GameObject3D
    {
        public Vector3 Position;
        public Vector3 Size;
        public Vector3 Color;
        public bool Destroyed;
    }

    public class Ball3D : GameObject3D
    {
        public float Radius;
        public Vector3 Velocity;

        public void Move(float dt)
        {
            Position += Velocity * dt;
        }
    }

    // Simple collision helper
    public static class CollisionHelper
    {
        public static bool SphereAABBCollision(Vector3 sphereCenter, float radius, Vector3 boxMin, Vector3 boxMax)
        {
            Vector3 closestPoint = new(
                MathHelper.Clamp(sphereCenter.X, boxMin.X, boxMax.X),
                MathHelper.Clamp(sphereCenter.Y, boxMin.Y, boxMax.Y),
                MathHelper.Clamp(sphereCenter.Z, boxMin.Z, boxMax.Z));
            Vector3 difference = sphereCenter - closestPoint;
            return difference.LengthSquared < radius * radius;
        }
    }

    // Simple Cube Mesh Helper (cube centered at origin, size 1)
    public static class MeshHelper
    {
        public static int CreateCubeMesh()
        {
            float s = 0.5f;
            float[] vertices =
            {
                // Positions          Normals         TexCoords
                -s,-s,-s, 0,0,-1, 0,0,
                 s,-s,-s, 0,0,-1, 1,0,
                 s, s,-s, 0,0,-1, 1,1,
                 s, s,-s, 0,0,-1, 1,1,
                -s, s,-s, 0,0,-1, 0,1,
                -s,-s,-s, 0,0,-1, 0,0,

                -s,-s, s, 0,0,1, 0,0,
                 s,-s, s, 0,0,1, 1,0,
                 s, s, s, 0,0,1, 1,1,
                 s, s, s, 0,0,1, 1,1,
                -s, s, s, 0,0,1, 0,1,
                -s,-s, s, 0,0,1, 0,0,

                -s, s, s, -1,0,0, 1,0,
                -s, s,-s, -1,0,0, 1,1,
                -s,-s,-s, -1,0,0, 0,1,
                -s,-s,-s, -1,0,0, 0,1,
                -s,-s, s, -1,0,0, 0,0,
                -s, s, s, -1,0,0, 1,0,

                 s, s, s, 1,0,0, 1,0,
                 s, s,-s, 1,0,0, 1,1,
                 s,-s,-s, 1,0,0, 0,1,
                 s,-s,-s, 1,0,0, 0,1,
                 s,-s, s, 1,0,0, 0,0,
                 s, s, s, 1,0,0, 1,0,

                -s,-s,-s, 0,-1,0, 0,1,
                 s,-s,-s, 0,-1,0, 1,1,
                 s,-s, s, 0,-1,0, 1,0,
                 s,-s, s, 0,-1,0, 1,0,
                -s,-s, s, 0,-1,0, 0,0,
                -s,-s,-s, 0,-1,0, 0,1,

                -s, s,-s, 0,1,0, 0,1,
                 s, s,-s, 0,1,0, 1,1,
                 s, s, s, 0,1,0, 1,0,
                 s, s, s, 0,1,0, 1,0,
                -s, s, s, 0,1,0, 0,0,
                -s, s,-s, 0,1,0, 0,1,
            };

            int vao = GL.GenVertexArray();
            int vbo = GL.GenBuffer();

            GL.BindVertexArray(vao);
            GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
            GL.BufferData(BufferTarget.ArrayBuffer, vertices.Length * sizeof(float), vertices, BufferUsageHint.StaticDraw);

            int stride = 8 * sizeof(float);
            GL.EnableVertexAttribArray(0);
            GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, stride, 0);
            GL.EnableVertexAttribArray(1);
            GL.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, stride, 3 * sizeof(float));
            GL.EnableVertexAttribArray(2);
            GL.VertexAttribPointer(2, 2, VertexAttribPointerType.Float, false, stride, 6 * sizeof(float));

            GL.BindVertexArray(0);

            return vao;
        }
    }

    // Simple texture helper creating a 1x1 white texture
    public static class TextureHelper
    {
        public static int CreateWhiteTexture()
        {
            int tex = GL.GenTexture();
            GL.BindTexture(TextureTarget.Texture2D, tex);
            byte[] whitePixel = { 255, 255, 255, 255 };
            GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba, 1, 1, 0,
                          PixelFormat.Rgba, PixelType.UnsignedByte, whitePixel);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
            return tex;
        }
    }

    // Helper shader compilation (use your embedded sources or paste your own)
    public static class ShaderHelper
    {
        private const string VertexShaderSource = @"
            #version 330 core
            layout(location = 0) in vec3 aPos;
            layout(location = 1) in vec3 aNormal;
            layout(location = 2) in vec2 aTexCoord;

            uniform mat4 model;
            uniform mat4 view;
            uniform mat4 projection;

            out vec3 FragPos;
            out vec3 Normal;
            out vec2 TexCoord;

            void main()
            {
                FragPos = vec3(model * vec4(aPos,1.0));
                Normal = mat3(transpose(inverse(model))) * aNormal;
                TexCoord = aTexCoord;
                gl_Position = projection * view * vec4(FragPos,1.0);
            }
        ";

        private const string FragmentShaderSource = @"
            #version 330 core
            out vec4 FragColor;

            in vec3 FragPos;
            in vec3 Normal;
            in vec2 TexCoord;

            uniform vec3 lightPos;
            uniform vec3 viewPos;
            uniform vec3 lightColor;
            uniform float lightIntensity;
            uniform vec3 matAmbient;
            uniform vec3 matDiffuse;
            uniform vec3 matSpecular;
            uniform float matShininess;
            uniform sampler2D uTexture;

            void main()
            {
                vec3 texColor = texture(uTexture, TexCoord).rgb;
                vec3 ambient = matAmbient * lightColor * lightIntensity;
                vec3 norm = normalize(Normal);
                vec3 lightDir = normalize(lightPos - FragPos);
                float diff = max(dot(norm, lightDir), 0.0);
                vec3 diffuse = diff * matDiffuse * lightColor * lightIntensity;
                vec3 viewDir = normalize(viewPos - FragPos);
                vec3 reflectDir = reflect(-lightDir, norm);
                float spec = pow(max(dot(viewDir, reflectDir), 0.0), matShininess);
                vec3 specular = spec * matSpecular * lightColor * lightIntensity;
                vec3 result = (ambient + diffuse + specular) * texColor;
                FragColor = vec4(result, 1.0);
            }
        ";

        public static int CompileDefaultShader()
        {
            int vertex = GL.CreateShader(ShaderType.VertexShader);
            GL.ShaderSource(vertex, VertexShaderSource);
            GL.CompileShader(vertex);
            GL.GetShader(vertex, ShaderParameter.CompileStatus, out int vStatus);
            if (vStatus == 0)
                throw new Exception($"Vertex shader compilation failed: {GL.GetShaderInfoLog(vertex)}");

            int fragment = GL.CreateShader(ShaderType.FragmentShader);
            GL.ShaderSource(fragment, FragmentShaderSource);
            GL.CompileShader(fragment);
            GL.GetShader(fragment, ShaderParameter.CompileStatus, out int fStatus);
            if (fStatus == 0)
                throw new Exception($"Fragment shader compilation failed: {GL.GetShaderInfoLog(fragment)}");

            int program = GL.CreateProgram();
            GL.AttachShader(program, vertex);
            GL.AttachShader(program, fragment);
            GL.LinkProgram(program);
            GL.GetProgram(program, GetProgramParameterName.LinkStatus, out int linkStatus);
            if (linkStatus == 0)
                throw new Exception($"Shader program linking failed: {GL.GetProgramInfoLog(program)}");

            GL.DeleteShader(vertex);
            GL.DeleteShader(fragment);

            return program;
        }
    }

    // Your camera class (implement as needed; can reuse your existing one)
    public class Camera
    {
        public Vector3 Position = new(0, 1.5f, 10);
        private Vector3 _front = new(0, 0, -1);

        public Vector3 Front => _front;
        public Vector3 Up { get; } = Vector3.UnitY;
        public Vector3 Right => Vector3.Normalize(Vector3.Cross(_front, Up));

        public float Yaw { get; private set; } = -MathHelper.PiOver2;
        public float Pitch { get; private set; }
        public float MovementSpeed { get; set; } = 2.5f;
        public float MouseSensitivity { get; set; } = 0.05f;

        public Matrix4 GetViewMatrix() => Matrix4.LookAt(Position, Position + _front, Up);

        public void UpdateDirection(float xOffset, float yOffset)
        {
            Yaw -= xOffset * MouseSensitivity;
            Pitch += yOffset * MouseSensitivity;
            Pitch = MathHelper.Clamp(Pitch, -MathHelper.PiOver2 + 0.01f, MathHelper.PiOver2 - 0.01f);

            _front.X = (float)(Math.Cos(Pitch) * Math.Cos(Yaw));
            _front.Y = (float)Math.Sin(Pitch);
            _front.Z = (float)(Math.Cos(Pitch) * Math.Sin(Yaw));
            _front = Vector3.Normalize(_front);
        }
    }

    class Program
    {
        static void Main()
        {
            var nativeWindowSettings = new NativeWindowSettings()
            {
                Size = new Vector2i(1280, 720),
                Title = "OpenTK 3D Breakout Sample"
            };

            using var window = new Game(GameWindowSettings.Default, nativeWindowSettings);
            window.Run();
        }
    }
}
