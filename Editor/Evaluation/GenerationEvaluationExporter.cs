using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Genix.Editor.Evaluation
{
    /// <summary>Exports raw evaluation observations and aggregate rates outside Unity's Assets folder.</summary>
    internal static class GenerationEvaluationExporter
    {

        internal static string CreateRunsCsv(IEnumerable<GenerationEvaluationRunRecord> runs)
        {
            StringBuilder csv = new();
            csv.AppendLine("scenario,kind,scene,area_provider,target_id,preset,seed,requested,placed,generation_succeeded,automatic_verdict,automatic_checks_passed,tested_candidates,rejected_candidates,minimum_placement_distance,top_rejection,stop_reason,layout_asset,layout_guid,visual_reviewable,visual_review_completed,visual_note_valid,visual_review_evidence_valid,layout_asset_missing,visual_rating,visual_notes");
            foreach (GenerationEvaluationRunRecord run in runs)
            {
                Append(csv, run.scenario, run.scenarioKind, run.scene, run.areaProviderId, run.targetId, run.preset, run.seed,
                    run.requestedCount, run.placedCount, run.generationSucceeded, run.AutomaticVerdict, run.AutomaticChecksPassed,
                    run.testedCandidates, run.rejectedCandidates, Number(run.minimumPlacementDistance), run.topRejection, run.stopReason,
                    run.layoutAssetPath, run.layoutGuid, run.HasLayoutReference, run.VisualReviewCompleted,
                    run.VisualReviewNoteValid, run.VisualReviewEvidenceValid, run.HasMissingLayoutAsset,
                    run.visualRating, run.visualNotes);
            }
            return csv.ToString();
        }

        internal static string CreateSummaryCsv(IEnumerable<GenerationEvaluationRunRecord> runs)
        {
            StringBuilder csv = new();
            csv.AppendLine("scenario,kind,runs,generation_success_rate,automatic_pass_rate,automatic_incomplete_rate,automatic_fail_rate,mean_completion_rate,visual_reviewable,visual_reviewed,visual_valid,visual_invalid_evidence,visual_missing_required_notes,visual_missing_layout_assets,visual_unbacked_ratings,visual_pass,visual_acceptable,visual_fail");
            foreach (IGrouping<(string Scenario, string Kind), GenerationEvaluationRunRecord> group in
                     runs.GroupBy(run => (run.scenario, run.scenarioKind)))
            {
                GenerationEvaluationRunRecord[] records = group.ToArray();
                int count = records.Length;
                int reviewable = records.Count(run => run.HasLayoutReference);
                int reviewed = records.Count(run => run.VisualReviewCompleted);
                Append(csv, group.Key.Scenario, group.Key.Kind, count,
                    Number(records.Count(run => run.generationSucceeded) / (double)count),
                    Number(records.Count(run => run.AutomaticVerdict == EvaluationAutomaticVerdict.Passed) / (double)count),
                    Number(records.Count(run => run.AutomaticVerdict == EvaluationAutomaticVerdict.Incomplete) / (double)count),
                    Number(records.Count(run => run.AutomaticVerdict == EvaluationAutomaticVerdict.Failed) / (double)count),
                    Number(records.Average(run => run.requestedCount > 0 ? run.placedCount / (double)run.requestedCount : 0d)),
                    reviewable,
                    reviewed,
                    records.Count(run => run.VisualReviewEvidenceValid),
                    records.Count(run => run.HasInvalidVisualReviewEvidence),
                    records.Count(run => !run.VisualReviewNoteValid),
                    records.Count(run => run.HasMissingLayoutAsset),
                    records.Count(run => !run.HasLayoutReference &&
                                         run.visualRating != EvaluationVisualRating.NotReviewed),
                    records.Count(run => run.HasLayoutReference && run.visualRating == EvaluationVisualRating.Pass),
                    records.Count(run => run.HasLayoutReference && run.visualRating == EvaluationVisualRating.Acceptable),
                    records.Count(run => run.HasLayoutReference && run.visualRating == EvaluationVisualRating.Fail));
            }
            return csv.ToString();
        }

        private static void Append(StringBuilder csv, params object[] values) =>
            csv.AppendLine(string.Join(",", values.Select(Escape)));

        private static string Escape(object value)
        {
            string text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
            return text.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0
                ? $"\"{text.Replace("\"", "\"\"")}\""
                : text;
        }

        private static string Number(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);

        private static void CopySuiteAsset(string suiteAssetPath, string outputDirectory)
        {
            if (string.IsNullOrWhiteSpace(suiteAssetPath))
                return;

            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName;
            if (string.IsNullOrWhiteSpace(projectRoot))
                return;

            string source = Path.Combine(projectRoot, suiteAssetPath);
            if (File.Exists(source))
                File.Copy(source, Path.Combine(outputDirectory, "suite.asset.yaml"), overwrite: true);
        }

        private static string Sanitize(string value)
        {
            string result = string.IsNullOrWhiteSpace(value) ? "Genix" : value.Trim();
            foreach (char invalid in Path.GetInvalidFileNameChars())
                result = result.Replace(invalid, '_');
            return result.Replace(' ', '_');
        }
    }
}
