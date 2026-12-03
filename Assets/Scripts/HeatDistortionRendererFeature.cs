
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;

public class HeatDistortionRendererFeature : ScriptableRendererFeature
{
    [SerializeField] private LayerMask heatDistortionLayer;

    private HeatDistortionPass pass;

    public override void Create()
    {
        pass = new HeatDistortionPass(heatDistortionLayer);
        pass.renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        pass.requiresIntermediateTexture = true;
    }

    public override void AddRenderPasses(
        ScriptableRenderer renderer,
        ref RenderingData renderingData)
    {
        if (renderingData.cameraData.cameraType != CameraType.Game)
            return;

        if (HeatDistortionEffect.ActiveCount <= 0)
            return;

        if (heatDistortionLayer.value == 0)
            return;

        renderer.EnqueuePass(pass);
    }

    protected override void Dispose(bool disposing)
    {
        pass = null;
    }

    private class HeatDistortionPass : ScriptableRenderPass
    {
        private static readonly int SceneTextureID =
            Shader.PropertyToID("_HeatDistortionScene");

        private readonly LayerMask layerMask;

        public HeatDistortionPass(LayerMask mask)
        {
            layerMask = mask;
        }

        private class BindData
        {
            public TextureHandle texture;
        }

        private class DrawData
        {
            public RendererListHandle rendererList;
        }

        public override void RecordRenderGraph(
            RenderGraph renderGraph,
            ContextContainer frameContext)
        {
            UniversalResourceData resources =
                frameContext.Get<UniversalResourceData>();

            // 1. Получаем изображение камеры после Transparent Pass.
            TextureHandle source = resources.activeColorTexture;
            
            if (!source.IsValid())
                return;

            // 2. Создаём отдельную текстуру для копирования.
            TextureDesc desc = renderGraph.GetTextureDesc(source);

            desc.name = "HeatDistortionScene";
            desc.msaaSamples = MSAASamples.None;
            desc.depthBufferBits = DepthBits.None;
            desc.clearBuffer = false;

            TextureHandle destination =
                renderGraph.CreateTexture(desc);
            
            // 3. Копируем изображение камеры.
            renderGraph.AddBlitPass(
                source,
                destination,
                Vector2.one,
                Vector2.zero,
                passName: "Capture Heat Distortion Scene"
            );

            // 4. Публикуем текстуру для Shader Graph.
            using (var builder =
                   renderGraph.AddRasterRenderPass<BindData>(
                       "Bind Heat Distortion Texture",
                       out var data))
            {
                data.texture = destination;

                // Используем destination как Render Attachment.
                // ReadWrite позволяет сохранить уже скопированное содержимое.
                builder.SetRenderAttachment(
                    destination,
                    0,
                    AccessFlags.ReadWrite
                );

                // Публикуем глобальную текстуру после выполнения прохода.
                builder.SetGlobalTextureAfterPass(
                    destination,
                    SceneTextureID
                );

                builder.SetRenderFunc(
                    static (BindData passData, RasterGraphContext context) => { }
                );
            }
            
            // 5. Создаём список объектов Heat Distortion.
            UniversalRenderingData renderingData =
                frameContext.Get<UniversalRenderingData>();

            UniversalCameraData cameraData =
                frameContext.Get<UniversalCameraData>();

            UniversalLightData lightData =
                frameContext.Get<UniversalLightData>();

            SortingSettings sortingSettings =
                new SortingSettings(cameraData.camera)
                {
                    criteria = SortingCriteria.CommonTransparent
                };

            DrawingSettings drawingSettings =
                new DrawingSettings(
                    new ShaderTagId("UniversalForward"),
                    sortingSettings
                );

            drawingSettings.SetShaderPassName(
                1, new ShaderTagId("UniversalForwardOnly"));

            drawingSettings.SetShaderPassName(
                2, new ShaderTagId("SRPDefaultUnlit"));

            FilteringSettings filteringSettings =
                new FilteringSettings(
                    RenderQueueRange.transparent,
                    layerMask
                );

            RendererListParams rendererListParams =
                new RendererListParams(
                    renderingData.cullResults,
                    drawingSettings,
                    filteringSettings
                );
            
            // 6. Отрисовываем эффекты поверх готовой сцены.
            using (var builder =
                   renderGraph.AddRasterRenderPass<DrawData>(
                       "Draw Heat Distortion",
                       out var data))
            {
                data.rendererList =
                    renderGraph.CreateRendererList(rendererListParams);

                builder.UseRendererList(data.rendererList);

                builder.UseGlobalTexture(
                    SceneTextureID,
                    AccessFlags.Read
                );

                builder.SetRenderAttachment(
                    resources.activeColorTexture,
                    0
                );

                builder.SetRenderAttachmentDepth(
                    resources.activeDepthTexture,
                    AccessFlags.Read
                );

                builder.SetRenderFunc(
                    static (DrawData passData, RasterGraphContext context) =>
                    {
                        context.cmd.DrawRendererList(
                            passData.rendererList
                        );
                    }
                );
            }
        }
    }
}
