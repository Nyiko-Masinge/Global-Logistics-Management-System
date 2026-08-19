import os
import re
from reportlab.lib.pagesizes import letter
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, HRFlowable
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib import colors

def convert_md_to_pdf(md_path, pdf_path):
    styles = getSampleStyleSheet()
    
    # Custom styles matching professional standards
    title_style = ParagraphStyle(
        'DocTitle',
        parent=styles['Normal'],
        fontName='Helvetica-Bold',
        fontSize=18,
        leading=22,
        textColor=colors.HexColor('#002B49'),
        spaceAfter=10
    )
    
    subtitle_style = ParagraphStyle(
        'DocSubTitle',
        parent=styles['Normal'],
        fontName='Helvetica',
        fontSize=10,
        leading=14,
        textColor=colors.HexColor('#4A5568'),
        spaceAfter=4
    )
    
    h1_style = ParagraphStyle(
        'H1',
        parent=styles['Normal'],
        fontName='Helvetica-Bold',
        fontSize=13,
        leading=16,
        textColor=colors.HexColor('#0F4C81'),
        spaceBefore=14,
        spaceAfter=6,
        keepWithNext=True
    )
    
    h2_style = ParagraphStyle(
        'H2',
        parent=styles['Normal'],
        fontName='Helvetica-Bold',
        fontSize=11,
        leading=14,
        textColor=colors.HexColor('#2D3748'),
        spaceBefore=10,
        spaceAfter=4,
        keepWithNext=True
    )
    
    body_style = ParagraphStyle(
        'Body',
        parent=styles['Normal'],
        fontName='Helvetica',
        fontSize=9.5,
        leading=13,
        textColor=colors.HexColor('#2D3748'),
        spaceAfter=6
    )
    
    bullet_style = ParagraphStyle(
        'Bullet',
        parent=styles['Normal'],
        fontName='Helvetica',
        fontSize=9.5,
        leading=13,
        textColor=colors.HexColor('#2D3748'),
        leftIndent=15,
        firstLineIndent=-10,
        spaceAfter=3
    )
    
    code_style = ParagraphStyle(
        'Code',
        parent=styles['Normal'],
        fontName='Courier',
        fontSize=8,
        leading=10,
        textColor=colors.HexColor('#1A202C'),
        backColor=colors.HexColor('#EDF2F7'),
        borderColor=colors.HexColor('#CBD5E0'),
        borderWidth=0.5,
        borderPadding=6,
        spaceAfter=6
    )

    doc = SimpleDocTemplate(
        pdf_path,
        pagesize=letter,
        rightMargin=54,
        leftMargin=54,
        topMargin=54,
        bottomMargin=54
    )
    
    story = []
    
    with open(md_path, 'r', encoding='utf-8') as f:
        lines = f.readlines()
        
    in_code_block = False
    code_lines = []
    
    for line in lines:
        stripped = line.strip()
        
        if stripped.startswith('```'):
            if in_code_block:
                code_text = "<br/>".join(code_lines)
                story.append(Paragraph(code_text, code_style))
                story.append(Spacer(1, 4))
                code_lines = []
                in_code_block = False
            else:
                in_code_block = True
            continue
            
        if in_code_block:
            escaped = line.replace('&', '&amp;').replace('<', '&lt;').replace('>', '&gt;')
            # Preserve spacing for code formatting
            escaped = escaped.replace(' ', '&nbsp;').replace('\t', '&nbsp;&nbsp;&nbsp;&nbsp;')
            code_lines.append(escaped)
            continue
            
        if not stripped:
            continue
            
        # Headers
        if stripped.startswith('# '):
            text = stripped[2:].replace('**', '')
            story.append(Paragraph(text, title_style))
            story.append(HRFlowable(width="100%", thickness=1, color=colors.HexColor('#002B49'), spaceBefore=2, spaceAfter=10))
        elif stripped.startswith('## '):
            text = stripped[3:].replace('**', '')
            story.append(Paragraph(text, h1_style))
        elif stripped.startswith('### '):
            text = stripped[4:].replace('**', '')
            story.append(Paragraph(text, h2_style))
        # Bullet lists
        elif stripped.startswith('* ') or stripped.startswith('- '):
            text = stripped[2:]
            while '**' in text:
                text = text.replace('**', '<b>', 1).replace('**', '</b>', 1)
            text = re.sub(r'\[([^\]]+)\]\([^\)]+\)', r'\1', text)
            bullet_html = f"&bull; {text}"
            story.append(Paragraph(bullet_html, bullet_style))
        # Numbered lists
        elif re.match(r'^\d+\.\s', stripped):
            text = stripped
            while '**' in text:
                text = text.replace('**', '<b>', 1).replace('**', '</b>', 1)
            text = re.sub(r'\[([^\]]+)\]\([^\)]+\)', r'\1', text)
            story.append(Paragraph(text, bullet_style))
        # Normal text
        else:
            text = stripped
            while '**' in text:
                text = text.replace('**', '<b>', 1).replace('**', '</b>', 1)
            text = re.sub(r'\[([^\]]+)\]\([^\)]+\)', r'\1', text)
            
            if 'Student Name:' in text or 'Student Number:' in text or 'Module Code:' in text or 'Project Part:' in text:
                story.append(Paragraph(text, subtitle_style))
            elif text.startswith('---'):
                story.append(HRFlowable(width="100%", thickness=0.5, color=colors.HexColor('#E2E8F0'), spaceBefore=6, spaceAfter=6))
            else:
                story.append(Paragraph(text, body_style))
                
    doc.build(story)
    print(f"Successfully compiled PDF to: {pdf_path}")

if __name__ == '__main__':
    md_path = 'PROG7311_NyikoMasinge_ST10434307_Part3_Report.md'
    pdf_path = 'PROG7311_NyikoMasinge_ST10434307_Part3_Report.pdf'
    convert_md_to_pdf(md_path, pdf_path)
