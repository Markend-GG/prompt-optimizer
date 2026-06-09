using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using PromptOptimizer.Windows.Models;

namespace PromptOptimizer.Windows.Services;

public sealed class PresetStore
{
	public async Task<List<PromptPreset>> LoadAsync()
	{
		List<PromptPreset> presets = await JsonFileStore.LoadAsync(AppPaths.PresetsFile, new List<PromptPreset>());
		if (presets.Count > 0)
		{
			return presets;
		}
		presets.Add(CreateDefaultPreset());
		await SaveAsync(presets);
		return presets;
	}

	public Task SaveAsync(List<PromptPreset> presets)
	{
		foreach (PromptPreset preset in presets)
		{
			Validate(preset);
			if (preset.CreatedAt == default(DateTimeOffset))
			{
				preset.CreatedAt = DateTimeOffset.UtcNow;
			}
			preset.UpdatedAt = DateTimeOffset.UtcNow;
		}
		return JsonFileStore.SaveAsync(AppPaths.PresetsFile, presets);
	}

	public static void Validate(PromptPreset preset)
	{
		if (string.IsNullOrWhiteSpace(preset.Name))
		{
			throw new InvalidOperationException("预设名称不能为空。");
		}
		if (!preset.TemplateBody.Contains("{{selected_text}}", StringComparison.Ordinal))
		{
			throw new InvalidOperationException("提示词预设必须包含 {{selected_text}}。");
		}
	}

	private static PromptPreset CreateDefaultPreset()
	{
		return new PromptPreset
		{
			Id = Guid.NewGuid(),
			Name = "中文提示词优化",
			Description = "把输入内容改写为更清晰、稳定、适合模型调用的中文提示词。",
			TemplateBody = "你是一个中文提示词优化器。请把用户给出的原始文本改写为更清晰、具体、可执行的高质量提示词。\n\n要求：\n1. 保留用户原意，不擅自增加无关目标。\n2. 明确任务、上下文、输出格式和约束。\n3. 去掉含糊表达，让模型更容易执行。\n4. 只输出优化后的提示词，不要解释过程。\n\n当前日期：{{date}}\n来源应用：{{app_name}}\n\n原始文本：\n{{selected_text}}",
			CreatedAt = DateTimeOffset.UtcNow,
			UpdatedAt = DateTimeOffset.UtcNow
		};
	}
}
