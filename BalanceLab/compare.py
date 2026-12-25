"""Run the same seed through the available policies and two sensitivity checks."""
import csv
from copy import deepcopy
import sys
from model import DEFAULT, simulate


def compare(out, defaults=DEFAULT):
    writer=csv.writer(out,lineterminator='\n')
    writer.writerow(['inputs','policy','bank_escape_pct','median_minutes','median_net','escape_pct','first_vault_median_minutes','vault_reach_pct'])
    for policy,chance in [('Vault',None),('Circuit',None),('Market',None),('Royale',None),('Vault',30),('Vault',65)]:
        c=deepcopy(defaults)
        c['strategy']=policy
        if chance is not None:c['routes']['Bank']['escape']=chance
        result=simulate(c)
        event=result['events'][-1]
        writer.writerow([result['hash'],policy,c['routes']['Bank']['escape'],result['minutes'][1],
                         result['series'][-1][1],result['escape'],event['times'][1],event['reach']])


if __name__=='__main__':
    compare(sys.stdout)
