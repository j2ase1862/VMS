# GS 신청 기능 리스트 xlsx 채우기 — 원본은 feature_list.json (제품설명서 6.1 · 사용자 매뉴얼 11.4 와 같은 원본)
#   python _gen_feature_list_xlsx.py --ktr <KTR 기능 리스트 xlsx> [--checklist <사전 체크리스트 xlsx>]
#   --ktr       : KTR 양식(번호 | 대분류 | 중분류 | 소분류 | 상세분류, 3행부터). 제자리에서 내용만 바꾼다(서식 유지).
#   --checklist : 사전 체크리스트의 '기능 리스트' 탭(제품명 | 대분류 | 중분류 | 소분류 | 상세내용 | 비고, 6행부터).
#                 앞 행과 같은 제품명 · 대분류 · 중분류는 비워 둔다(원래 양식).
# 덮어쓰기 전에 사본을 남기는 것은 호출하는 쪽에서 한다.
import argparse, copy, io, json, os
import openpyxl

HERE = os.path.dirname(os.path.abspath(__file__))
data = json.load(io.open(os.path.join(HERE, "feature_list.json"), encoding="utf-8"))
items = data["items"]
assert [f["no"] for f in items] == list(range(1, len(items) + 1)), "번호가 1 부터 이어지지 않습니다"


def copy_style(ws, src_row, dst_row, ncol):
    for c in range(1, ncol + 1):
        s, d = ws.cell(src_row, c), ws.cell(dst_row, c)
        if s.has_style:
            d._style = copy.copy(s._style)
    if ws.row_dimensions[src_row].height is not None:
        ws.row_dimensions[dst_row].height = ws.row_dimensions[src_row].height


def clear_rows(ws, first, ncol):
    for r in range(first, ws.max_row + 1):
        for c in range(1, ncol + 1):
            ws.cell(r, c).value = None


def fill_ktr(path):
    wb = openpyxl.load_workbook(path)
    ws = wb.active
    first, ncol = 3, 5
    assert [ws.cell(2, c).value for c in range(1, 6)] == ["번호", "대분류", "중분류", "소분류", "상세분류"], "KTR 양식 머리글이 다릅니다"
    last_styled = max(r for r in range(first, ws.max_row + 1) if ws.cell(r, 1).value is not None)
    clear_rows(ws, first, ncol)
    for i, f in enumerate(items):
        r = first + i
        if r > last_styled:
            copy_style(ws, last_styled, r, ncol)
        det = f["detail"] + ("\n※ " + f["note"] if f["note"] else "")
        for c, v in enumerate([f["no"], f["big"], f["mid"], f["small"], det], 1):
            ws.cell(r, c).value = v
    wb.save(path)
    print(f"KTR {len(items)} 항목 → {path}")


def fill_checklist(path):
    wb = openpyxl.load_workbook(path)
    ws = wb["기능 리스트"]
    first, ncol = 6, 6
    assert [ws.cell(5, c).value for c in range(1, 7)] == ["제품명", "대분류", "중분류", "소분류", "상세내용", "비고"], "체크리스트 양식 머리글이 다릅니다"
    product = ws.cell(first, 1).value
    last_styled = max(r for r in range(first, ws.max_row + 1) if ws.cell(r, 4).value is not None)
    clear_rows(ws, first, ncol)
    prev = (None, None)
    for i, f in enumerate(items):
        r = first + i
        if r > last_styled:
            copy_style(ws, last_styled, r, ncol)
        big = f["big"] if f["big"] != prev[0] else None
        mid = f["mid"] if (f["big"], f["mid"]) != prev else None
        for c, v in enumerate([product if i == 0 else None, big, mid, f["small"], f["detail"], f["note"] or None], 1):
            ws.cell(r, c).value = v
        prev = (f["big"], f["mid"])
    wb.save(path)
    print(f"체크리스트 기능 리스트 탭 {len(items)} 항목 → {path}")


ap = argparse.ArgumentParser()
ap.add_argument("--ktr")
ap.add_argument("--checklist")
a = ap.parse_args()
if a.ktr:
    fill_ktr(a.ktr)
if a.checklist:
    fill_checklist(a.checklist)
