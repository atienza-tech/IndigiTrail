INDIGITRAIL - CHALLENGE QUIZ: INCOMPLETE SUBMISSION NOTICE
================================================================

Purpose:
- Allows the Submit button to be clicked while some items are unanswered.
- If incomplete, shows a 2.8-second non-blocking notice containing unanswered item numbers.
- Blocks manual grading/submission until every quiz question has an answer.
- Preserves the existing timeout behavior: at 00:00, the current answers
  are automatically submitted, and missing answers count as incorrect.
- Preserves scoring, quiz sets, questions, CentralSaveSystem, and save keys.
- Applies to all scenes using IndigiTrailChallengeQuizManager.

Files in this ZIP:
  IndigiTrail_ChallengeQuiz_Notice_UnitySep2026.patch
  IndigiTrail_ChallengeQuiz_Notice_WebSep2026.patch
  README.txt

IMPORTANT: No complete C# source file is supplied, since replacing the full
script risks overwriting newer changes in your post-merge project.

Installation steps (Windows CMD + Git):
  1. Save and close Unity. Confirm your prior merge is complete.
  2. Create a backup or commit your current project before changing files.
  3. Extract this ZIP into your Unity repository ROOT alongside the Assets folder.
  4. Open CMD in that repository root.
  5. Try the patch that matches the Unity project archive:

     git apply --check "IndigiTrail_ChallengeQuiz_Notice_UnitySep2026.patch"

     If the check succeeds (no output), apply:

     git apply "IndigiTrail_ChallengeQuiz_Notice_UnitySep2026.patch"

  6. If step 5 check FAILS, do NOT apply that patch. Instead try:

     git apply --check "IndigiTrail_ChallengeQuiz_Notice_WebSep2026.patch"

     If THIS check succeeds, apply:

     git apply "IndigiTrail_ChallengeQuiz_Notice_WebSep2026.patch"

  7. If BOTH checks fail, STOP. Your current manager differs from both archived
     versions. Upload your CURRENT Assets/Scripts/Quiz/IndigiTrailChallengeQuizManager.cs
     to ChatGPT for a tailored patch. Do not force-apply or overwrite the script.
  8. Reopen Unity, ensure there are no compilation errors, and test in Play Mode.
  9. Remove the two .patch files and this README from the repository root before
     committing if you do not want them in source control.

Verification:
  git diff -- "Assets/Scripts/Quiz/IndigiTrailChallengeQuizManager.cs"

Test scenarios:
  A. Answer 0/10, click SUBMIT: notice appears, no result, no score saved.
  B. Answer 7/10, click SUBMIT: notice lists missing numbers, attempt continues.
  C. Answer 10/10, click SUBMIT: original scoring and results work.
  D. When quiz timer reaches 00:00, previous automatic-submission behavior remains.
  E. Leave and resume an in-progress quiz; saved selections still load.

Validation performed:
- Both patch variants passed `git apply --check` and `git apply` on the respective
  archived quiz-manager files available in this conversation.
- Static logic checks passed. Unity compilation, Play Mode, WebGL and Firebase
  execution have NOT been tested in your current project.
