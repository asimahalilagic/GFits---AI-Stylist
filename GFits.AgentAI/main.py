from fastapi import FastAPI, Body
from pydantic import BaseModel
from typing import List, Optional
import uvicorn
from learning_agent import LearningAgent

app = FastAPI(title="GFits AI Agent API")
agent = LearningAgent()

class Product(BaseModel):
    id: str
    name: str
    brand: str
    category: str
    styleTags: Optional[List[dict]] = None

class RecommendationRequest(BaseModel):
    preferences: str
    products: List[dict]
    seedProductId: Optional[str] = None

class ParseRequest(BaseModel):
    message: str
    availableStyleTags: Optional[List[str]] = None
    availableTrendTags: Optional[List[str]] = None

@app.post("/recommend")
async def generate_recommendation(request: RecommendationRequest):
    product_ids, score = agent.think(request.preferences, request.products, request.seedProductId)
    return {
        "productIds": product_ids,
        "score": score,
        "agentState": "optimized"
    }

@app.post("/learn")
async def learn_from_feedback(feedback: dict = Body(...)):
    agent.learn(feedback)
    return {
        "status": "learned",
        "training_samples": agent.training_samples_count,
        "message": "Feedback processed and learned"
    }

@app.post("/train")
async def train_from_dataset(dataset: dict = Body(...)):
    dataset_list = dataset.get('dataset', [])
    agent.train_from_dataset(dataset_list)
    stats = agent.get_learning_stats()
    return {
        "status": "trained",
        "stats": stats,
        "message": f"Trained on {len(dataset_list)} samples"
    }

@app.post("/parse")
async def parse_styling_request(request: ParseRequest):
    result = agent.parse_styling_request(
        request.message,
        request.availableStyleTags,
        request.availableTrendTags
    )
    return result

@app.get("/status")
def get_status():
    stats = agent.get_learning_stats()
    return {
        "status": "active",
        "mode": "autonomous",
        "engine": "scikit-learn-v1",
        "learning": stats
    }

if __name__ == "__main__":
    uvicorn.run(app, host="0.0.0.0", port=8000)
