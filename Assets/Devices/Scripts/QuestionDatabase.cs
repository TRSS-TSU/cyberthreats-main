using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewQuestionDatabase", menuName = "Quiz/Question Database")]
public class QuestionDatabase : ScriptableObject
{
    public List<QuestionData> questions;
}
