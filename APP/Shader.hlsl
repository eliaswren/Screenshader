
struct VertexInputType
{
    float3 position : POSITION;
};

struct PixelInputType
{
    float4 position : SV_POSITION;
};

PixelInputType VS(VertexInputType input)
{
    PixelInputType output;
    output.position = float4(input.position, 1.0);
    return output;
}

cbuffer ConstantBuffer : register(b0)
{
    int bufferTime;
    int bufferFrame;
    int2 padding;  
}

float4 PS(PixelInputType input) : SV_TARGET
{
    /*
    float xPos = input.position.x / 1920.0f;
    float yPos = input.position.y / 1080.0f;
    
    float brightness1 = (sin(3 * xPos + (bufferTime / 500.0)) / 2) + 0.5;
    float brightness2 = (sin(yPos + (bufferFrame / 25.0)) / 2) + 0.5;
    float brightness3 = (sin(((xPos + yPos) / 2) + (((bufferFrame / 25.0) % (bufferTime / 500.0))) / 2) / 2) +0.5;
    return float4(brightness1, brightness2, brightness3, 1.0f);
    */
    
    
    float threshold = fmod(bufferTime / 5.0f, 1920);
    
    if (input.position.x > threshold)
    {
        return float4(0.0f, 0.0f, 0.0f, 1.0f);
    }
    
    return float4(1.0f, 1.0f, 1.0f, 1.0f);
    
    
    //return float4(1.0f, 0.0f, 0.0f, 1.0f);
}