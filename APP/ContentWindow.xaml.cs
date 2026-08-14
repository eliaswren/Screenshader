using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using SharpGen.Runtime;     // required for ComObject
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Vortice;
using Vortice.D3DCompiler;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.Direct3D11.Debug;
using Vortice.DXGI;
using Vortice.Mathematics;
using Windows.Storage;

namespace APP
{
    public sealed partial class ContentWindow : Window
    {

        private IDXGIDevice dxgiDevice;
        private IDXGISwapChain1 swapChain1Temp;
        private IDXGISwapChain2 swapChain;
        private ID3D11Device device;
        private ID3D11DeviceContext deviceContext;
        private ID3D11Texture2D backBuffer;
        private ID3D11RenderTargetView renderTargetView;
        private Vortice.WinUI.ISwapChainPanelNative swapChainPanel;
        private ID3D11VertexShader vertexShader;
        private ID3D11PixelShader pixelShader;
        private ID3D11Buffer vertexBuffer;
        private ID3D11Buffer indexBuffer;
        private uint stride = sizeof(float) * 3;
        private uint offset = 0;
        private ID3D11InputLayout inputLayout;
        private Color4 canvasColor;
        private Viewport viewport;
        private ID3D11Debug? iD3D11Debug;
        private bool sendToUIThread = true;
        private DateTimeOffset firstUpdate;
        int frameCount = 0;
        private ID3D11Buffer constantBuffer;
        private ID3D11Buffer uniformBuffer;
        [StructLayout(LayoutKind.Sequential, Pack = 16)]
        private struct ConstantBufferData
        {
            public int bufferTime;
            public int bufferFrame;
            public Int2 padding;
        }
        private CancellationTokenSource cts;

        // Pixel shader reloading
        string pixelFilePath;
        bool pixelReloadSignal = false;


        public ContentWindow()
        {
            InitializeComponent();
            ExtendsContentIntoTitleBar = true;
            InitializeDirectX();
            this.Closed += Window_Closed;
        }

        private void Window_Closed(object sender, WindowEventArgs args)
        {
            cts.Cancel();
            deviceContext.ClearState();
            deviceContext.Flush();

            device.Dispose();
            deviceContext.Dispose();
            swapChain.Dispose();
            backBuffer.Dispose();
            renderTargetView.Dispose();
            vertexShader.Dispose();
            pixelShader.Dispose();
            vertexBuffer.Dispose();
            indexBuffer.Dispose();
            swapChainPanel.Dispose();
            constantBuffer.Dispose();
            cts.Dispose();


            //iD3D11Debug.ReportLiveDeviceObjects(
            //    ReportLiveDeviceObjectFlags.Detail |
            //    ReportLiveDeviceObjectFlags.IgnoreInternal);
            //iD3D11Debug.Dispose();
            GC.Collect();
        }

        private async void SwapChainCanvas_Loaded(object sender, RoutedEventArgs e)
        {
            CreateSwapChain();
            CreateResources();
            SetRenderState();
            //timer.Start();
            //threadTimer.Change(0, 1000 / 100);
            cts = new CancellationTokenSource();
            await Task.Run(async () =>
            {
                InitRenderLoop(cts.Token);
            });
        }

        private async Task InitRenderLoop(CancellationToken cancellationToken)
        {
            using PeriodicTimer periodicTimer = new(TimeSpan.FromMilliseconds(1000 / 120));
            try
            {
                while (await periodicTimer.WaitForNextTickAsync(cancellationToken) && !cancellationToken.IsCancellationRequested)
                {
                    if (sendToUIThread)
                    {
                        sendSwapChainToUIThread();
                    }
                    Update();
                    Draw();
                    
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { Debug.WriteLine("InitRenderLoop Unhandled exception: ", ex); }
        }

        void sendSwapChainToUIThread()
        {
            Task.Run(() =>
                {
                    var coreInput = SwapChainCanvas.CreateCoreIndependentInputSource(InputPointerSourceDeviceKinds.None);
                }
            );
            sendToUIThread = false;
        }

        private void Update()
        {
            // updating timer and frame count global variables 
            if (frameCount == 0)
            {
                firstUpdate = DateTimeOffset.Now;
            }
            TimeSpan elapsedTimeSpan = DateTimeOffset.Now - firstUpdate;
            frameCount++;

            // Checking for pixel shader update signal
            if (pixelReloadSignal)
            {
                updatePixelShaders(pixelFilePath);
                pixelReloadSignal = false;
            }

            // Pushing variables to constant buffer)
            ConstantBufferData data = new ConstantBufferData();
            data.bufferFrame = frameCount;
            data.bufferTime = (int)elapsedTimeSpan.TotalMilliseconds;

            // TESTING: using theoretically faster .Map() than .UpdateSubresource(). MUST UPDATE CreateResources and SetRenderState to use.
            /*
            var uniformBufferMapped = deviceContext.Map(uniformBuffer, 0, MapMode.WriteDiscard, Vortice.Direct3D11.MapFlags.None);
            Marshal.StructureToPtr(data, uniformBufferMapped.DataPointer, false);
            deviceContext.Unmap(uniformBuffer, 0);
            */
            deviceContext.UpdateSubresource(data, constantBuffer);
        }

        private void Draw()
        {
            deviceContext.OMSetRenderTargets(renderTargetView);
            deviceContext.ClearRenderTargetView(renderTargetView, canvasColor);
            deviceContext.DrawIndexed(3, 0, 0);
            swapChain.Present(1, PresentFlags.None);
            //swapChain.Present(0, PresentFlags.DoNotWait);
        }

        private void InitializeDirectX()
        {
            canvasColor = new Color4(1.0f, 1.0f, 1.0f, 1.0f);

            FeatureLevel[] featureLevels = new FeatureLevel[]
            {
                FeatureLevel.Level_11_1,
                FeatureLevel.Level_11_0,
                FeatureLevel.Level_10_1,
                FeatureLevel.Level_10_0,
                FeatureLevel.Level_9_3,
                FeatureLevel.Level_9_2,
                FeatureLevel.Level_9_1
            };

            ID3D11Device tempDevice;
            ID3D11DeviceContext tempContext;
            DeviceCreationFlags deviceCreationFlags = DeviceCreationFlags.BgraSupport;
#if DEBUG  
            //deviceCreationFlags |= DeviceCreationFlags.Debug;
#endif

            //Searching for dedicated gpu
            IDXGIAdapter1? adapter = null;
            DXGI.CreateDXGIFactory1(out IDXGIFactory1? TMPfactory1);
            for (uint i = 0; TMPfactory1.EnumAdapters1(i, out IDXGIAdapter1 enumAdapter).Success; i++)
            {
                AdapterDescription1 adapterDesc = enumAdapter.Description1;
                if ((adapterDesc.Flags & AdapterFlags.Software) != 0)
                {
                    enumAdapter.Dispose();
                    continue;
                }
                adapter = enumAdapter;
                break;
            }
            TMPfactory1?.Dispose();


            D3D11.D3D11CreateDevice(adapter,
                DriverType.Unknown,
                deviceCreationFlags,
                featureLevels,
                out tempDevice,
                out tempContext).CheckError();
            device = tempDevice;
            deviceContext = tempContext;
            adapter?.Dispose();

            //iD3D11Debug = device.QueryInterfaceOrNull<ID3D11Debug>();
            dxgiDevice = device.QueryInterface<IDXGIDevice>();
        }

        private void CreateSwapChain()
        {
            ComObject comObject = new ComObject(SwapChainCanvas);
            swapChainPanel = comObject.QueryInterfaceOrNull<Vortice.WinUI.ISwapChainPanelNative>();
            comObject.Dispose();

            SwapChainDescription1 swapChainDesc = new SwapChainDescription1()
            {
                Stereo = false,
                Width = (uint)SwapChainCanvas.Width,
                Height = (uint)SwapChainCanvas.Height,
                BufferCount = 2,
                BufferUsage = Usage.RenderTargetOutput,
                Format = Format.B8G8R8A8_UNorm,
                SampleDescription = new SampleDescription(1, 0),
                Scaling = Scaling.Stretch,
                AlphaMode = Vortice.DXGI.AlphaMode.Premultiplied,
                Flags = SwapChainFlags.FrameLatencyWaitableObject,
                // TESTING
                SwapEffect = SwapEffect.FlipSequential
                //SwapEffect = SwapEffect.FlipDiscard
            };

            IDXGIAdapter1 dxgiAdapter = dxgiDevice.GetParent<IDXGIAdapter1>();
            IDXGIFactory2 dxgiFactory2 = dxgiAdapter.GetParent<IDXGIFactory2>();
            swapChain1Temp = dxgiFactory2.CreateSwapChainForComposition(device, swapChainDesc, null);
            swapChain = swapChain1Temp.QueryInterface<IDXGISwapChain2>();
            swapChain.MaximumFrameLatency = 3;
            dxgiAdapter.Dispose();
            dxgiFactory2?.Dispose();
            dxgiDevice.Dispose();

            backBuffer = swapChain.GetBuffer<ID3D11Texture2D>(0);
            renderTargetView = device.CreateRenderTargetView(backBuffer);
            IDXGISurface dxgiSurface = backBuffer.QueryInterface<IDXGISurface>();
            swapChainPanel?.SetSwapChain(swapChain);
            dxgiSurface.Dispose();

            viewport = new Viewport
            {
                X = 0.0f,
                Y = 0.0f,
                Width = (float)SwapChainCanvas.Width,
                Height = (float)SwapChainCanvas.Height,
                MinDepth = 0.0f,
                MaxDepth = 1.0f

            };
        }

        private void CreateResources()
        {
            //string shaderFile = Path.Combine(AppContext.BaseDirectory, "Shader.hlsl");
            string vertexShaderFile = Path.Combine(AppContext.BaseDirectory, "VertexShader.hlsl");
            string pixelShaderFile = Path.Combine(AppContext.BaseDirectory, "PixelShader.hlsl");

            Debug.Write("\n\nPixel shader filepath: ");
            Debug.WriteLine(pixelShaderFile);


            var vertexEntryPoint = "VS";
            var vertexProfile = "vs_5_0";
            ReadOnlyMemory<byte> vertexShaderByteCode = Compiler.CompileFromFile(vertexShaderFile, vertexEntryPoint, vertexProfile);

            var pixelEntryPoint = "PS";
            var pixelProfile = "ps_5_0";
            ReadOnlyMemory<byte> pixelShaderByteCode = Compiler.CompileFromFile(pixelShaderFile, pixelEntryPoint, pixelProfile);

            vertexShader = device.CreateVertexShader(vertexShaderByteCode.Span);
            pixelShader = device.CreatePixelShader(pixelShaderByteCode.Span);

            float[] vertices = new float[]
            {
                -1.0f, -1.0f, 0f,   // Bottom Left
                -1.0f, 3.0f, 0f,    // Beyond Top Left
                3.0f, -1.0f, 0f     // Beyond Bottom Right
            };
            BufferDescription vertexBufferDesc = new BufferDescription()
            {
                Usage = ResourceUsage.Default,
                ByteWidth = (uint)(sizeof(float) * 3 * vertices.Length),
                BindFlags = BindFlags.VertexBuffer,
                CPUAccessFlags = CpuAccessFlags.None
            };

            using DataStream dsVertex = DataStream.Create(vertices, true, true);
            vertexBuffer = device.CreateBuffer(vertexBufferDesc, dsVertex);

            InputElementDescription[] inputElements = new InputElementDescription[]
            {
                new InputElementDescription("POSITION", 0, Format.R32G32B32_Float, 0, 0),
            };
            inputLayout = device.CreateInputLayout(inputElements, vertexShaderByteCode.Span);

            // BUFFER TESTING
            var constantBufferDescription = new BufferDescription((uint)Marshal.SizeOf<ConstantBufferData>(), BindFlags.ConstantBuffer);
            constantBuffer = device.CreateBuffer(constantBufferDescription);

            // .Map() Testing
            /*
            var uniformBufferDescription = new BufferDescription(
                (uint)Marshal.SizeOf<ConstantBufferData>(), 
                BindFlags.ConstantBuffer, 
                ResourceUsage.Dynamic, 
                CpuAccessFlags.Write);
            uniformBuffer = device.CreateBuffer(uniformBufferDescription);
            */
        }

        private void SetRenderState()
        {
            deviceContext.VSSetShader(vertexShader, null, 0);
            deviceContext.PSSetShader(pixelShader, null, 0);

            deviceContext.IASetVertexBuffers(0, new[] { vertexBuffer }, new[] { stride }, new[] { offset });

            int[] indices = new int[]
            {
                0, 1, 2,
            };

            BufferDescription indexBufferDesc = new BufferDescription
            {
                Usage = ResourceUsage.Default,
                ByteWidth = (uint)(sizeof(uint) * indices.Length),
                BindFlags = BindFlags.IndexBuffer,
                CPUAccessFlags = CpuAccessFlags.None
            };

            using DataStream dsIndex = DataStream.Create(indices, true, true);
            indexBuffer = device.CreateBuffer(indexBufferDesc, dsIndex);
            deviceContext.IASetIndexBuffer(indexBuffer, Format.R32_UInt, 0);
            deviceContext.IASetInputLayout(inputLayout);
            inputLayout.Dispose();
            deviceContext.IASetPrimitiveTopology(PrimitiveTopology.TriangleStrip);

            deviceContext.RSSetViewports(new Viewport[] { viewport });

            // Binding the buffer to slot 0 for the pixel shader
            deviceContext.PSSetConstantBuffers(0, new[] { constantBuffer });
            // .Map() Testing
            //deviceContext.PSSetConstantBuffers(0, new[] { uniformBuffer });
        }

        // Currently not easily debuggable
        public void SignalPixelShaderUpdate(string pixelShaderPath)
        {
            pixelFilePath = pixelShaderPath;
            pixelReloadSignal = true;
        }

        private void updatePixelShaders(string pixelShaderPath)
        {
            var pixelEntryPoint = "PS";
            var pixelProfile = "ps_5_0";

            try
            {
                Debug.Write("\n\nUpdating pixel shader: ");
                Debug.WriteLine(pixelShaderPath);
                ReadOnlyMemory<byte> pixelShaderByteCode = Compiler.CompileFromFile(pixelShaderPath, pixelEntryPoint, pixelProfile);
                //ReadOnlyMemory<byte> pixelShaderByteCode = Compiler.Compile(await FileIO.ReadTextAsync(pixelFile), pixelEntryPoint, "PixelShaderSourceName.hlsl",pixelProfile);
                pixelShader = device.CreatePixelShader(pixelShaderByteCode.Span);
                deviceContext.PSSetShader(pixelShader, null, 0);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("\n\nUnresolved exception in updatePixelShaders: ", ex, "\n");
            }
        }
    }
}
