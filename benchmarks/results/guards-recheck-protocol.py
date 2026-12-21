import io,os,shutil,subprocess,tarfile,tempfile
from pathlib import Path
r=Path(__file__).resolve().parents[2]
archive=subprocess.check_output(['git','archive','d5b4103'],cwd=r)
out=r/'benchmarks/results'
with tempfile.TemporaryDirectory(prefix='guards-recheck-') as tmp:
 roots={}
 for name in ['baseline','candidate']:
  root=Path(tmp)/name;root.mkdir()
  with tarfile.open(fileobj=io.BytesIO(archive)) as tf:tf.extractall(root,filter='data')
  for folder in ['benchmarks/Arch.Behaviors.Benchmarks']+(['Arch.Behaviors','Arch.Behaviors.SourceGenerators'] if name=='candidate' else []):
   shutil.rmtree(root/folder)
   shutil.copytree(r/folder,root/folder,ignore=shutil.ignore_patterns('bin','obj'))
  p=root/'benchmarks/Arch.Behaviors.Benchmarks/Program.cs'
  s=p.read_text();assert ' ? 0 : 250;' in s
  s=s.replace(' ? 0 : 250;', ' ? 0 : 2000;').replace('64, 32);','4096, 512);')
  p.write_text(s);roots[name]=root
  subprocess.run(['dotnet','build','benchmarks/Arch.Behaviors.Benchmarks/Arch.Behaviors.Benchmarks.csproj','-c','Release','--verbosity','quiet'],cwd=root,check=True)
 env=os.environ.copy();env.pop('DOTNET_TieredCompilation',None)
 for run,name in enumerate(['baseline','candidate','candidate','baseline'],1):
  subprocess.run(['dotnet','run','--project','benchmarks/Arch.Behaviors.Benchmarks/Arch.Behaviors.Benchmarks.csproj','-c','Release','--no-build','--','--suite','hot','--filter','A=32/E=4096/B=1/','--output',str(out/f'guards-recheck-{run}-{name}.jsonl'),'--runtime-ref','d5b4103' if name=='baseline' else 'working-tree','--harness-ref','d5b4103+focused-2000ms-4096iterations'],cwd=roots[name],env=env,check=True)
