export interface QuestionAnswer {
    questionNumber: number;
    question: string;
    answers: Answer[];
}

export interface Answer {
    answerText: string;
    points: number;
}

