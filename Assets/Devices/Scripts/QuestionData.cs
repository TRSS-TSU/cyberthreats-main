using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class QuestionData
{
    public string questionText;
    public bool isTrueFalse;

    public List<string> answers;
    public int correctAnswerIndex;
}
