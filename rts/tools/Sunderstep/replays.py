"""Record the three Sunderstep scenarios with the installed game's own tools."""
import argparse
from pathlib import Path
import re
import subprocess


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('repo', type=Path)
    parser.add_argument('output', type=Path, help='A new output directory')
    parser.add_argument('--no-build', action='store_true', help='Reuse existing Release builds')
    args = parser.parse_args()
    root = args.repo.resolve() / 'rts'
    scripts = root / 'data/scripts'
    names = ['spillway', 'south_core', 'south_pools']
    for name in names:
        if not (scripts / f'sunderstep_{name}.json').is_file():
            parser.error('Install the full Sunderstep scenario set first.')
    if args.output.exists():
        parser.error('Choose a new directory to protect previous recordings.')
    if not args.no_build:
        for tool in ['BalanceHarness', 'ReplayCheck']:
            subprocess.run(['dotnet', 'build', str(root / 'tools' / tool), '-c', 'Release'], check=True)
    args.output.mkdir(parents=True)
    def run(tool, *options):
        assembly = 'Rts.Tools.' + tool
        dll = root / 'build/bin' / assembly / 'Release/net8.0' / (assembly + '.dll')
        result = subprocess.run(['dotnet', str(dll), '--data', str(root / 'data'), *options],
                                text=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        if result.returncode or 'warning:' in result.stdout.lower():
            raise SystemExit(result.stdout)
        return result.stdout
    for name in names:
        stem = 'sunderstep_' + name
        replay = str(args.output / (stem + '.rtsreplay'))
        log = run('BalanceHarness', '--script', str(scripts / (stem + '.json')), '--record', replay)
        result = run('ReplayCheck', '--replay', replay)
        (args.output / (stem + '.log')).write_text(log + result, encoding='utf-8')
        match = re.search(r'STATE_HASH=([0-9a-fA-F]{16})', log)
        if not match or 'REPLAY OK final=' + match.group(1) not in result:
            raise SystemExit(stem + ' did not verify. See the saved log.')
        print(stem, result.strip(), flush=True)


if __name__ == '__main__':
    main()
