# -*- coding: utf-8 -*-
import sys
import os
import json
import pandas as pd
import google.generativeai as genai

API_KEY = os.environ.get("GEMINI_API_KEY")

if not API_KEY:
    print(json.dumps({
        "error": True,
        "mensaje": "GEMINI_API_KEY no está configurada. Verifica appsettings.json"
    }), file=sys.stderr)
    sys.exit(1)

genai.configure(api_key=API_KEY)

def process_excel(file_path, file_name):
    """
    Procesa el archivo Excel usando Gemini API y retorna un análisis en formato JSON.
    
    Args:
        file_path: Ruta completa del archivo
        file_name: Nombre del archivo original
    
    Returns:
        String con formato JSON conteniendo el análisis.
    """
    if not os.path.exists(file_path):
        raise FileNotFoundError(f"El archivo no existe: {file_path}")
    
    try:
        xls = pd.ExcelFile(file_path)
        
        df_productos = pd.read_excel(xls, 'Maestro_Productos')
        df_stock = pd.read_excel(xls, 'Stock_Actual')
        df_ventas = pd.read_excel(xls, 'Historial_Ventas')

        str_productos = df_productos.to_string(index=False)
        str_stock = df_stock.to_string(index=False)
        
        df_ventas['Fecha'] = pd.to_datetime(df_ventas['Fecha'])
        df_ventas_resumen = df_ventas.groupby(['ID_Producto', pd.Grouper(key='Fecha', freq='ME')])['Cantidad'].sum().reset_index()
        str_ventas = df_ventas_resumen.to_string(index=False)

        prompt = f"""
        Actúa como un experto Analista de Inventarios y Supply Chain.
        Tienes tres fuentes de datos (Productos, Stock Actual y Ventas Históricas mensuales).

        TU TAREA:
        Analizar el riesgo de quiebre de stock y sugerir compras.

        DATOS:
        --- PRODUCTOS ---
        {str_productos}

        --- STOCK ACTUAL Y LEAD TIME (Tiempo reposición) ---
        {str_stock}

        --- VENTAS MENSUALES HISTÓRICAS ---
        {str_ventas}

        INSTRUCCIONES DE SALIDA:
        Devuelve ÚNICAMENTE un JSON válido (sin markdown, sin explicaciones previas).
        El JSON debe tener esta estructura exacta:
        {{
            "analisis_general": "Resumen ejecutivo de la situación del inventario en 1 frase.",
            "alertas_criticas": [
                {{
                    "id_producto": "ID",
                    "nombre": "Nombre",
                    "motivo_alerta": "Explicación breve (ej: Stock 5, Demanda proyectada 20, Lead time alto)",
                    "nivel_urgencia": "ALTA/MEDIA/BAJA"
                }}
            ],
            "sugerencias_compra": [
                {{
                    "id_producto": "ID",
                    "cantidad_sugerida": número_entero,
                    "justificacion": "Breve razón basada en datos históricos"
                }}
            ]
        }}
        """

        model = genai.GenerativeModel('gemini-2.5-flash')
        response = model.generate_content(prompt)
        
        json_str = response.text
        if "```json" in json_str:
            json_str = json_str.replace("```json", "").replace("```", "")
        
        json_obj = json.loads(json_str) 
        
        return json.dumps(json_obj, indent=4, ensure_ascii=False)

    except Exception as e:
        error_json = {
            "error": True,
            "mensaje": f"Fallo en el procesamiento con IA: {str(e)}",
            "archivo": file_name
        }
        return json.dumps(error_json, ensure_ascii=False)

if __name__ == "__main__":
    if len(sys.argv) != 3:
        print("Error: Se requieren 2 argumentos (ruta del archivo y nombre del archivo)", file=sys.stderr)
        sys.exit(1)
    
    try:
        file_path = sys.argv[1]
        file_name = sys.argv[2]
        
        result = process_excel(file_path, file_name)
        print(result)
        
    except Exception as e:
        print(f"Error: {str(e)}", file=sys.stderr)
        sys.exit(1)