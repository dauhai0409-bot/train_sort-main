from pathlib import Path 
text=Path('Duc/Scripts/Core/GridTapHandler.Movement.cs').read_text(encoding='utf-8') 
for i,line in enumerate(text.splitlines(),1): 
AstarPathfindingProjectif 'if (finalTargetNode != null)' in line: 
Ducprint(i, repr(line)) 
