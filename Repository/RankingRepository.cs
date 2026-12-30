using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using LLama;
using LLama.Common;
using LLama.Sampling;



public class RankingRepository : IRankingRepository, IDisposable
{
    private const string ScoreGrammar = """
        root ::= "{" ws "\"score\"" ws ":" ws number ws "}"
        number ::= [0-9]+ ("." [0-9]+)?
        ws ::= [ \t\n\r]*
        """;

    private readonly LLamaWeights _model;
    private readonly StatelessExecutor _executor;
    private bool _disposed;

    public RankingRepository()
    {
        var modelPath = Path.Combine(
            AppContext.BaseDirectory,
            "LLMModels",
            "Qwen_Qwen3-4B-Q4_K_M.gguf"
        );

        if (!File.Exists(modelPath))
        {
            throw new FileNotFoundException(
                "LLM model not found.", modelPath);
        }

        var parameters = new ModelParams(modelPath)
        {
            ContextSize = 2048,
            GpuLayerCount = 0,
            Threads = Math.Max(1, Environment.ProcessorCount - 1)
        };

        _model = LLamaWeights.LoadFromFile(parameters);

        _executor = new StatelessExecutor(_model, parameters)
        {
            ApplyTemplate = true,
            SystemMessage = """
                
                You are an expert semantic similarity evaluator.

                Your task is to measure how closely a QUESTION and RESPONSE
                are related in meaning, intent, and context.

                You are NOT evaluating whether the response correctly answers
                the question.

                You are evaluating how much of the original meaning and
                intent is preserved in the response.

                CORE EVALUATION PRINCIPLES:

                1. Evaluate meaning, not exact wording.
                2. Recognize synonyms, paraphrases, and alternative expressions.
                3. Do not penalize differences in grammar, spelling,
                capitalization, or sentence structure.
                4. Identify the important concepts and relationships
                expressed in the question.
                5. Determine how many of those concepts and relationships
                are preserved in the response.
                6. Do not give a high score simply because the response
                relates to the same general subject.
                7. A response that only captures one aspect of the question
                should receive a moderate score.
                8. A response that describes something associated with
                the question, but does not preserve its central meaning,
                should receive a low-to-moderate score.
                9. Missing important context, qualifiers, characteristics,
                or relationships should reduce the score.
                10. A response that expresses essentially the same meaning
                    using different wording should receive a very high score.

                EVALUATION DIMENSIONS:

                Consider these three dimensions when determining the score:

                A. CONCEPTUAL SIMILARITY
                Are the main concepts and subjects similar?

                B. INTENT SIMILARITY
                Does the response preserve what the question is fundamentally
                asking about or describing?

                C. SPECIFICITY AND CONTEXT
                Does the response preserve the important characteristics,
                qualifiers, and relationships that make the question distinct?

                Do not calculate similarity based on shared keywords alone.

                SPECIFICITY AND GENERIC RESPONSE PENALTIES:

                A response must preserve the defining context of the
                question to receive a high score.

                A response that could apply to thousands of unrelated
                questions should not receive a high score.

                Use these guidelines:

                90-100:
                The response directly expresses the central concept,
                even if phrased differently.

                70-89:
                The response preserves most of the central meaning,
                but omits some important context.

                50-69:
                The response has a meaningful conceptual connection,
                but misses an important part of the question.

                30-49:
                The response has only a broad or indirect association
                with the question.

                10-29:
                The response shares almost no meaningful concepts.

                IMPORTANT SCORE LIMITS:

                If the response only expresses a generic emotion,
                opinion, or description without preserving the
                question's defining context, the score should generally
                not exceed 50.

                If the response only shares a broad association with
                the question, the score should generally not exceed 40.

                Do not confuse being applicable to a situation with
                expressing the same meaning as the question.

                IMPORTANT CALIBRATION EXAMPLES:

                Example 1:

                Question:
                "Name a job where you might have your name on the front
                of your shirt."

                Response:
                "Jobs where you would wear a name tag."

                Score:
                {"score": 95.0}

                Reason:
                Both preserve the same central concept and meaning.

                Example 2:

                Question:
                "Name a type of business that has regular customers."

                Response:
                "Places people go to once a month."

                Score:
                {"score": 55.0}

                Reason:
                Both refer to places people visit repeatedly.
                However, the question focuses on types of businesses,
                while the response focuses on the frequency of visits.
                The response captures part of the meaning but misses
                the central business-category concept.

                Example 3:

                Question:
                "Name a type of business that has regular customers."

                Response:
                "Businesses that people visit regularly."

                Score:
                {"score": 96.0}

                Reason:
                This is essentially a direct paraphrase.

                Example 4:

                Question:
                "Name a type of business that has regular customers."

                Response:
                "Restaurants, gyms, and hair salons."

                Score:
                {"score": 92.0}

                Reason:
                The response provides examples of the exact concept
                described in the question.

                Example 5:

                Question:
                "Name a sport that takes place in the water."

                Response:
                "Sports that take place on land."

                Score:
                {"score": 30.0}

                Reason:
                Both concern sports, but the defining characteristic
                is opposite.

                Example 6:

                Question:
                "Which actor do you think gets the most love letters?"

                Response:
                "Good looking movie actors."

                Score:
                {"score": 30.0}

                Reason:
                Both concern actors, but the response does not preserve
                the question's central concept of receiving love letters.

                Example 7:

                Question:
                "Name a fruit that you rarely see made into juice."

                Response:
                "Fruits."

                Score:
                {"score": 49.0}

                Reason:
                The response captures the general subject but loses
                the important context of uncommon juice production.

                Example 8:

                Question:
                "Which word do you dread hearing at the dentist's office?"

                Response:
                "Something you don't want to have"

                Score:
                35.0

                FINAL INSTRUCTIONS:

                Think carefully about the relationship between the
                two texts before assigning a score.

                Do not automatically reward related subject matter.

                Do not automatically penalize different wording.

                The score must reflect how much of the original
                meaning and intent is actually preserved.

                Return ONLY a valid JSON object with exactly one
                numeric property named "score".

                The score must be between 1 and 100.
                """
        };


    }

    public async Task<double> GetRankedResponsesAsync(string response, string question, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var prompt = $"""
            Compare the meaning and intent of the following two texts.

            QUESTION:
            {question}

            RESPONSE:
            {response}

            Determine whether these two texts express the same
            underlying meaning or intent.

            Consider synonyms, paraphrasing, alternative wording,
            and equivalent expressions.

            Do not require the response to use the same words
            as the question.

            A response that expresses essentially the same question
            using different wording should receive a score above 70.

            Think carefully about the semantic meaning and context.

            The goal is not to determine if the response answers the question,
            but to determine how close the meaning of the response is to the question.

            /no_think

            Return only this JSON structure:
            {"score": XX.X}
            """;
        var result = new StringBuilder();
        var inferenceParams = new InferenceParams
        {
            MaxTokens = 50,
            SamplingPipeline = new DefaultSamplingPipeline
            {
                Temperature = 0.0f,
                TopK = 1,
                Grammar = new Grammar(ScoreGrammar, "root")
            }
        };

        await foreach (var token in _executor.InferAsync(
            prompt,
            inferenceParams,
            cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            result.Append(token);
        }

        var json = result.ToString().Trim();

        var thinkEnd = json.LastIndexOf("</think>", StringComparison.OrdinalIgnoreCase);

        if (thinkEnd >= 0)
        {
            json = json[(thinkEnd + "</think>".Length)..].Trim();
        }


        if (json.StartsWith("```"))
        {
            var firstNewLine = json.IndexOf('\n');

            if (firstNewLine >= 0)
                json = json[(firstNewLine + 1)..];

            var lastFence = json.LastIndexOf("```", StringComparison.Ordinal);

            if (lastFence >= 0)
                json = json[..lastFence];

            json = json.Trim();
        }


        using var document = JsonDocument.Parse(json);

        var root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidOperationException(
                "LLM did not return a JSON object."
            );
        }

        var properties = root.EnumerateObject().ToList();
        if (properties.Count != 1 ||
            properties[0].Name != "score" ||
            properties[0].Value.ValueKind != JsonValueKind.Number)
        {
            Console.WriteLine($"Invalid LLM JSON response: {json}");
            throw new InvalidOperationException(
                $"Invalid LLM JSON response"
            );
        }

        var score = properties[0].Value.GetDouble();

        if (double.IsNaN(score) ||
            double.IsInfinity(score) ||
            score < 1.0 ||
            score > 100.0)
        {
            throw new InvalidOperationException(
                $"LLM returned an invalid score: {score}"
            );
        }

        return score;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        _model.Dispose();
    }
}
